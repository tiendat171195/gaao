using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Số liệu đi dạo — GDD G30 + G43 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class WalkConfig
    {
        public float TickSeconds = 1f / 30f;

        // ---- bé đi lại (Phase 17: nhìn bằng mắt bé, kéo lên = đi, kéo ngang = xoay) ----
        /// <summary>Đi dạo thong thả (chậm hơn lúc săn quái 3,4 m/s).</summary>
        public float MoveSpeed = 3f;

        /// <summary>Kéo xuống = lùi chậm (phần của MoveSpeed).</summary>
        public float BackSpeed = 0.45f;

        /// <summary>Kéo ngang hết cỡ: xoay bấy nhiêu độ mỗi giây.</summary>
        public float TurnSpeed = 120f;

        /// <summary>Tự đi tới chỗ đã chạm: quay đầu nhanh bấy nhiêu độ mỗi giây.</summary>
        public float AutoTurnSpeed = 300f;

        public float StillBelow = 0.15f;

        /// <summary>1 lượt dạo dài bấy nhiêu giây (bé thấm mệt thì về).</summary>
        public float Duration = 150f;

        // ---- đồ mọc quanh bé ----
        public int StartItems = 8;
        public int MaxItems = 12;
        public float SpawnEvery = 4.5f;

        /// <summary>Đồ mới mọc cách bé SpawnMin..SpawnMax mét, phần lớn (AheadChance) ở phía trước mặt cho bé nhìn thấy.</summary>
        public float SpawnMin = 4f;
        public float SpawnMax = 18f;
        public float AheadChance = 0.65f;

        /// <summary>Đồ trên đất xa bé quá bấy nhiêu mét thì tan (chỗ khác mọc đồ mới).</summary>
        public float DespawnBeyond = 30f;

        /// <summary>Tỉ lệ đồ mới mọc ra: hoa / Coin / quả mọng / hạt giống / chỗ đánh hơi.</summary>
        public float[] ItemWeights = { 42f, 14f, 16f, 8f, 20f };

        /// <summary>Bé đi qua cách đồ bấy nhiêu mét thì nhặt.</summary>
        public float PickRadius = 0.75f;

        /// <summary>Đồng Coin rơi trên cỏ: CoinMin..CoinMax (+ nơi càng xa càng nhiều: +0..+2).</summary>
        public int CoinMin = 1;
        public int CoinMax = 3;

        /// <summary>Chỗ đánh hơi: bé đứng yên gần đó bấy nhiêu giây thì đào lên hạt giống (SniffSeedChance) hoặc Coin.</summary>
        public float SniffReach = 0.95f;
        public float SniffSeconds = 1.2f;
        public float SniffSeedChance = 0.5f;
        public int SniffCoinMin = 2;
        public int SniffCoinMax = 5;

        // ---- bướm + bạn nhỏ ----
        public int Butterflies = 3;
        public float ButterflyReach = 0.9f;
        public float ButterflySpeed = 1.2f;
        public float ButterflyRespawn = 5f;

        /// <summary>Mỗi lượt dạo có FriendChance bạn nhỏ đang ở nhà (quanh điểm mốc nhà bạn, lang thang trong FriendHomeRadius mét).</summary>
        public float FriendChance = 0.75f;
        public float FriendHomeRadius = 3.5f;

        /// <summary>Bé tới gần bạn nhỏ trong FriendSee mét là thấy bạn (gợi ý), FriendReach mét là chào nhau được.</summary>
        public float FriendSee = 12f;
        public float FriendReach = 1.4f;
        public float FriendSpeed = 1.1f;

        /// <summary>Chào nhau xong bạn nhỏ đi cùng bé bấy nhiêu giây rồi về nhà. Gặp được: bạn tặng FriendCoins Coin.</summary>
        public float FriendFollow = 25f;
        public int FriendCoins = 3;

        // ---- khám phá (Phase 17) ----
        /// <summary>Tìm thấy 1 điểm mốc (lần đầu): LandmarkCoins + LandmarkCoinsPerPlace × chỉ số nơi.</summary>
        public int LandmarkCoins = 6;
        public int LandmarkCoinsPerPlace = 2;

        /// <summary>Mốc % khám phá 1 nơi (mỗi mốc thưởng 1 lần): 25% / 50% / 75% / hết.</summary>
        public float[] Milestones = { 0.25f, 0.5f, 0.75f, 1f };
        public int[] MilestoneCoins = { 10, 15, 20, 40 };

        /// <summary>Điểm mốc chưa biết trong tầm này: gợi ý "phía trước có gì đó".</summary>
        public float HintRange = 16f;

        // ---- về nhà ----
        /// <summary>Mỗi ngày bé đi dạo tối đa bấy nhiêu lượt (bé cũng cần nghỉ).</summary>
        public int WalksPerDay = 3;
        public float MinEnergy = 15f;
        public float EnergyCost = 7f;
        public float SatietyCost = 5f;

        /// <summary>Đi dạo xong bé vui hẳn: +Mood (về sớm hơn FullMoodAfter giây thì vui ít hơn).</summary>
        public float Mood = 12f;
        public float FullMoodAfter = 40f;
        public float BerryMood = 3f;
        public float BerrySatiety = 4f;
        public float ButterflyMood = 2f;

        /// <summary>Mỗi mét đi được bấy nhiêu điểm Tốc độ (vẫn theo trần điểm tập mỗi ngày).</summary>
        public float SpeedPerMeter = 0.03f;

        /// <summary>Ép được loài hoa mới vào sổ: thưởng thêm bấy nhiêu Coin.</summary>
        public int NewFlowerCoins = 5;

        public int LandmarkReward(int place) => LandmarkCoins + LandmarkCoinsPerPlace * Math.Max(0, place);
    }

    public enum WalkItemKind { Flower = 0, Coin = 1, Berry = 2, Seed = 3, Sniff = 4, Butterfly = 5, Friend = 6 }

    /// <summary>1 thứ trên bản đồ. Value: loài hoa / số Coin / loại hạt (CropKind) / nơi của bạn nhỏ.</summary>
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

        /// <summary>Bướm / bạn nhỏ: hướng + đích đang đi tới; bạn nhỏ: đã gặp chưa, đã thấy chưa, đang đi cùng / về nhà.</summary>
        public float VX, VY, TargetX, TargetY;
        public bool Met;
        public bool Seen;
        public float StayLeft;
        public bool Leaving;

        /// <summary>Bạn nhỏ: chỗ nhà (đi lang thang quanh đây, đi cùng bé xong thì về đây).</summary>
        public float HomeX, HomeY;
    }

    public enum WalkEventKind
    {
        Picked = 0, SniffStart = 1, Dug = 2, FriendArrived = 3, FriendMet = 4, FriendLeft = 5, Butterfly = 6, Spawned = 7, TimeUp = 8,
        Landmark = 9, Milestone = 10, Bump = 11, Arrived = 12,
    }

    /// <summary>
    /// 1 việc vừa xảy ra trong lượt dạo. FriendArrived = bé vừa thấy bạn nhỏ từ xa; Landmark: Value = chỉ số điểm mốc;
    /// Milestone: Value = chỉ số mốc % khám phá; Bump = bé đi đụng cây / đá; Arrived = tự đi tới chỗ đã chạm.
    /// </summary>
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

    /// <summary>Đồ nhặt được + thứ khám phá được trong 1 lượt dạo (cộng khi về nhà).</summary>
    public sealed class WalkLoot
    {
        /// <summary>Tổng Coin (nhặt + đào + bạn tặng + điểm mốc + mốc khám phá).</summary>
        public int Coins;
        public readonly int[] Seeds = new int[4];
        public readonly int[] Flowers = new int[WalkPlaces.FlowerCount];
        public int Berries;
        public int Butterflies;
        public int Sniffs;
        public bool FriendMet;

        /// <summary>Điểm mốc tìm thấy lần đầu trong lượt này (chỉ số) + Coin thưởng.</summary>
        public readonly List<int> Landmarks = new List<int>();
        public int LandmarkCoins;

        /// <summary>Mốc % khám phá vừa đạt trong lượt này (chỉ số trong WalkConfig.Milestones) + Coin thưởng.</summary>
        public readonly List<int> Milestones = new List<int>();
        public int MilestoneCoins;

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

        /// <summary>Số món nhặt được (hoa + Coin rơi + quả mọng + hạt + chỗ đào + bạn nhỏ + điểm mốc mới).</summary>
        public int Found;
    }

    /// <summary>
    /// 1 lượt đi dạo (Phase 12.4; Phase 17: bản đồ khám phá nhìn bằng mắt bé) — C# thuần, chạy theo bước cố định. KHÔNG có quái, không máu.
    /// Bé đi trên bản đồ cố định của nơi đó (<see cref="WalkMap"/>): kéo = đi tới / lùi / xoay, chạm = tự tìm đường tới chỗ / món đồ.
    /// Đi qua hoa / Coin / quả mọng / hạt là nhặt; đứng yên cạnh chỗ đất lấp lánh thì bé đánh hơi rồi đào lên quà; chạm bướm = vờn bướm;
    /// bạn nhỏ ở quanh nhà mình (tới gần để chào, chào xong bạn đi cùng 1 đoạn). Đi tới đâu sương mù tan tới đó (lưu lại cho lần sau),
    /// tới gần điểm mốc lạ là tìm thấy, đủ mốc % khám phá thì được thưởng. Hết giờ (hoặc bấm về nhà) thì <see cref="Done"/>.
    /// Cùng seed + cùng lệnh = cùng diễn biến.
    /// </summary>
    public sealed class WalkSimulation
    {
        private enum Control { None, Drive, Move, Auto }

        private readonly WalkConfig _cfg;
        private readonly SeededRandom _rng;
        private readonly List<WalkItem> _items = new List<WalkItem>();
        private readonly float[] _butterflyBack;
        private readonly bool _friendHome;
        private readonly int _landmarksBefore;
        private int _landmarks;
        private int _milestones;
        private Control _control;
        private float _driveF, _driveT, _moveX, _moveY;
        private List<float> _path;
        private int _pathI;
        private int _goalItem;
        private float _repathT, _stuckT, _bumpT, _bumpCool;
        private float _revealX, _revealY;
        private float _spawnT;
        private int _nextId = 1;

        // vết chân của bé (bạn nhỏ đi cùng thì đi theo vết này, không vướng cây)
        private readonly List<float> _trail = new List<float>();

        /// <param name="savedFog">Sương mù đã xua ở nơi này từ các lượt trước (WalkFog.Save), null = chưa đi lần nào.</param>
        /// <param name="landmarks">Điểm mốc đã tìm thấy ở nơi này (bit i = điểm mốc i).</param>
        /// <param name="milestones">Số mốc % khám phá đã nhận thưởng ở nơi này.</param>
        public WalkSimulation(int place, ulong seed, WalkConfig cfg = null, string savedFog = null, int landmarks = 0, int milestones = 0)
        {
            _cfg = cfg ?? new WalkConfig();
            Place = Math.Max(0, Math.Min(WalkPlaces.Count - 1, place));
            Map = WalkMap.For(Place);
            Fog = new WalkFog(Map, savedFog);
            _rng = new SeededRandom(seed, 61UL);
            _landmarks = _landmarksBefore = landmarks;
            _milestones = Math.Max(0, milestones);
            ExploredBefore01 = Fog.Explored01;
            PetX = Map.StartX;
            PetY = Map.StartY;
            Yaw = Map.StartYaw;
            _revealX = PetX;
            _revealY = PetY;
            Fog.Reveal(PetX, PetY, WalkMap.RevealRadius);
            Remember();
            for (int i = 0; i < _cfg.StartItems; i++) Spawn(false, true);
            _butterflyBack = new float[Math.Max(0, _cfg.Butterflies)];
            for (int i = 0; i < _butterflyBack.Length; i++) SpawnButterfly(false);
            _friendHome = _rng.NextDouble() < _cfg.FriendChance;
            if (_friendHome) SpawnFriend();
        }

        public WalkConfig Config => _cfg;
        public int Place { get; }
        public WalkPlaceDef Def => WalkPlaces.Def(Place);
        public WalkMap Map { get; }

        /// <summary>Sương mù của nơi này (đã gồm phần vừa xua trong lượt).</summary>
        public WalkFog Fog { get; }

        public float PetX { get; private set; }
        public float PetY { get; private set; }

        /// <summary>Hướng bé nhìn (radian, 0 = Bắc +Y, dương = quay sang phải / Đông).</summary>
        public float Yaw { get; private set; }

        public float FaceX => (float)Math.Sin(Yaw);
        public float FaceY => (float)Math.Cos(Yaw);

        /// <summary>Bé đang thật sự di chuyển (đứng xoay tại chỗ không tính).</summary>
        public bool Moving { get; private set; }

        /// <summary>Tốc độ thật vừa đi (m/s) — View nhún bước theo số này.</summary>
        public float Speed { get; private set; }

        /// <summary>Đang đứng trên cầu / bến gỗ.</summary>
        public bool OnBridge { get; private set; }

        /// <summary>Bé đang đứng đánh hơi chỗ nào (Id), 0 = không.</summary>
        public int Sniffing { get; private set; }

        /// <summary>Quãng đường bé đã đi (mét).</summary>
        public float Meters { get; private set; }

        public float Time { get; private set; }
        public float TimeLeft => Math.Max(0f, _cfg.Duration - Time);
        public bool Done { get; private set; }

        /// <summary>Lượt này bạn nhỏ có ở nhà không (đã định từ đầu theo seed).</summary>
        public bool FriendComing => _friendHome;

        /// <summary>Bạn nhỏ (còn trên bản đồ), null nếu không có / đã về nhà.</summary>
        public WalkItem Friend
        {
            get
            {
                foreach (WalkItem it in _items)
                    if (it.Kind == WalkItemKind.Friend && it.Alive) return it;
                return null;
            }
        }

        /// <summary>% khám phá lúc bắt đầu lượt này và bây giờ (0..1).</summary>
        public float ExploredBefore01 { get; }
        public float Explored01 => Fog.Explored01;

        /// <summary>Điểm mốc đã tìm thấy (gồm các lượt trước), bit i = điểm mốc i.</summary>
        public int LandmarkMask => _landmarks;
        public bool LandmarkFound(int i) => (_landmarks & (1 << i)) != 0;

        public int LandmarksFound
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Map.Landmarks.Count; i++)
                    if (LandmarkFound(i)) n++;
                return n;
            }
        }

        /// <summary>Số mốc % khám phá đã nhận thưởng (gồm các lượt trước).</summary>
        public int MilestonesDone => _milestones;

        /// <summary>Đang tự đi tới chỗ đã chạm (theo đường tìm được).</summary>
        public bool AutoWalking => _control == Control.Auto;

        /// <summary>Đường đang tự đi (x0, y0, x1, y1...), từ điểm kế tiếp tới đích. Rỗng nếu không tự đi.</summary>
        public IReadOnlyList<float> Path => _path ?? (IReadOnlyList<float>)Array.Empty<float>();
        public int PathIndex => _pathI;

        /// <summary>Món đồ đang tự đi tới (Id), 0 = đi tới 1 chỗ trên đất.</summary>
        public int GoalItem => _control == Control.Auto ? _goalItem : 0;

        public IReadOnlyList<WalkItem> Items => _items;
        public readonly List<WalkEvent> Events = new List<WalkEvent>();
        public readonly WalkLoot Loot = new WalkLoot();

        public WalkItem Find(int id)
        {
            foreach (WalkItem it in _items)
                if (it.Id == id) return it;
            return null;
        }

        // ================================================================== lệnh

        /// <summary>
        /// Cần điều khiển kiểu mắt bé: forward 1 = đi thẳng, -1 = lùi; turn 1 = xoay phải. Kéo là thôi tự đi.
        /// Thả tay (cả 2 ≈ 0) thì dừng — trừ khi đang tự đi tới chỗ đã chạm.
        /// </summary>
        public void SetDrive(float forward, float turn)
        {
            forward = Clamp(forward, -1f, 1f);
            turn = Clamp(turn, -1f, 1f);
            if (Math.Abs(forward) < 0.05f && Math.Abs(turn) < 0.05f)
            {
                if (_control == Control.Drive) _control = Control.None;
                return;
            }
            _control = Control.Drive;
            _driveF = forward;
            _driveT = turn;
            _path = null;
        }

        /// <summary>Đi theo hướng trên bản đồ (x Đông, y Bắc; bot + test dùng). Dài hơn 1 thì tự thu về 1. (0, 0) = dừng.</summary>
        public void SetMove(float x, float y)
        {
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m > 1f)
            {
                x /= m;
                y /= m;
            }
            if (m < _cfg.StillBelow)
            {
                if (_control == Control.Move) _control = Control.None;
                return;
            }
            _control = Control.Move;
            _moveX = x;
            _moveY = y;
            _path = null;
        }

        /// <summary>Chạm 1 chỗ trên đất: bé tự tìm đường đi tới (vướng cây / nước thì tới chỗ gần nhất đứng được). Không tới được: false.</summary>
        public bool GoTo(float x, float y) => StartPath(x, y, 0);

        /// <summary>Chạm 1 món đồ / bướm / bạn nhỏ: bé tự đi tới (đồ di chuyển thì đuổi theo).</summary>
        public bool GoToItem(int id)
        {
            WalkItem it = Find(id);
            return it != null && it.Alive && StartPath(it.X, it.Y, id);
        }

        /// <summary>Dừng lại (thôi tự đi / thôi đi).</summary>
        public void Stop()
        {
            _control = Control.None;
            _path = null;
        }

        /// <summary>Bấm "về nhà" sớm.</summary>
        public void Finish() => Done = true;

        private bool StartPath(float x, float y, int item)
        {
            List<float> p = Map.FindPath(PetX, PetY, x, y);
            if (p == null || p.Count < 2) return false;
            _path = p;
            _pathI = 0;
            _goalItem = item;
            _control = Control.Auto;
            _repathT = 0.5f;
            _stuckT = 0f;
            return true;
        }

        // ================================================================== mỗi nhịp

        public void Step()
        {
            Events.Clear();
            if (Done) return;
            float dt = _cfg.TickSeconds;
            Time += dt;
            MovePet(dt);
            foreach (WalkItem it in _items) it.Age += dt;
            Explore();
            UpdateButterflies(dt);
            UpdateFriend(dt);
            Collect(dt);
            _spawnT += dt;
            if (_spawnT >= _cfg.SpawnEvery)
            {
                _spawnT = 0f;
                if (CountGround() < _cfg.MaxItems) Spawn(true, false);
            }
            Despawn();
            _items.RemoveAll(it => !it.Alive);
            if (Time >= _cfg.Duration)
            {
                Done = true;
                Events.Add(new WalkEvent { Kind = WalkEventKind.TimeUp, X = PetX, Y = PetY });
            }
        }

        private void MovePet(float dt)
        {
            float want = 0f, vx = 0f, vy = 0f;
            switch (_control)
            {
                case Control.Drive:
                {
                    Yaw = Wrap(Yaw + _driveT * _cfg.TurnSpeed * Deg * dt);
                    float speed = _driveF >= 0f ? _driveF * _cfg.MoveSpeed : _driveF * _cfg.MoveSpeed * _cfg.BackSpeed;
                    want = Math.Abs(speed);
                    vx = (float)Math.Sin(Yaw) * speed;
                    vy = (float)Math.Cos(Yaw) * speed;
                    break;
                }
                case Control.Move:
                {
                    float m = (float)Math.Sqrt(_moveX * _moveX + _moveY * _moveY);
                    TurnToward((float)Math.Atan2(_moveX, _moveY), _cfg.AutoTurnSpeed * dt);
                    want = _cfg.MoveSpeed * Math.Min(1f, m);
                    vx = _moveX / Math.Max(1e-4f, m) * want;
                    vy = _moveY / Math.Max(1e-4f, m) * want;
                    break;
                }
                case Control.Auto:
                    FollowPath(dt, out want, out vx, out vy);
                    break;
            }

            float x0 = PetX, y0 = PetY, x = PetX + vx * dt, y = PetY + vy * dt;
            bool was = OnBridge;
            Map.Collide(ref x, ref y, WalkMap.PetRadius, was);
            PetX = x;
            PetY = y;
            OnBridge = Map.BridgeAt(x, y) >= 0;
            float moved = WalkMap.Dist(x0, y0, x, y);
            Speed = moved / dt;
            Moving = Speed > 0.25f;
            Meters += moved;
            if (_trail.Count < 2 || WalkMap.Dist(_trail[_trail.Count - 2], _trail[_trail.Count - 1], x, y) > 0.5f) Remember();

            // đụng cây / đá: muốn đi mà gần như đứng yên
            _bumpCool -= dt;
            if (want > 1f && Speed < want * 0.35f)
            {
                _bumpT += dt;
                if (_bumpT >= 0.15f && _bumpCool <= 0f)
                {
                    _bumpCool = 1f;
                    Events.Add(new WalkEvent { Kind = WalkEventKind.Bump, X = PetX + FaceX * 0.5f, Y = PetY + FaceY * 0.5f });
                }
                if (_control == Control.Auto)
                {
                    _stuckT += dt;
                    if (_stuckT > 0.6f) Repath();
                    if (_stuckT > 2f) Stop();   // kẹt hẳn: thôi
                }
            }
            else
            {
                _bumpT = 0f;
                _stuckT = Math.Max(0f, _stuckT - dt);
            }
        }

        /// <summary>Tự đi theo đường: quay đầu về điểm kế tiếp rồi bước tới (lệch nhiều thì đi chậm lại cho kịp quay).</summary>
        private void FollowPath(float dt, out float want, out float vx, out float vy)
        {
            want = vx = vy = 0f;
            if (_path == null)
            {
                _control = Control.None;
                return;
            }
            if (_goalItem != 0)
            {
                WalkItem it = Find(_goalItem);
                if (it == null || !it.Alive || (it.Kind == WalkItemKind.Friend && it.Met))
                {
                    Stop();
                    return;
                }
                bool moves = it.Kind == WalkItemKind.Butterfly || it.Kind == WalkItemKind.Friend;
                if (moves && (_repathT -= dt) <= 0f)
                {
                    _repathT = 0.5f;
                    if (Map.Clear(PetX, PetY, it.X, it.Y))
                    {
                        _path = new List<float> { it.X, it.Y };
                        _pathI = 0;
                    }
                    else Repath();
                    if (_path == null) return;
                }
                if (it.Kind == WalkItemKind.Sniff && WalkMap.Dist(PetX, PetY, it.X, it.Y) <= _cfg.SniffReach * 0.7f)
                {
                    Arrive();   // tới chỗ đánh hơi: đứng yên cho bé đánh hơi
                    return;
                }
            }
            while (_pathI * 2 + 1 < _path.Count)
            {
                float wx = _path[_pathI * 2], wy = _path[_pathI * 2 + 1];
                bool last = _pathI * 2 + 2 >= _path.Count;
                if (WalkMap.Dist(PetX, PetY, wx, wy) > (last ? 0.25f : 0.45f)) break;
                _pathI++;
            }
            if (_pathI * 2 + 1 >= _path.Count)
            {
                Arrive();
                return;
            }
            float tx = _path[_pathI * 2], ty = _path[_pathI * 2 + 1];
            float diff = TurnToward((float)Math.Atan2(tx - PetX, ty - PetY), _cfg.AutoTurnSpeed * dt);
            float dist = WalkMap.Dist(PetX, PetY, tx, ty);
            bool lastLeg = _pathI * 2 + 2 >= _path.Count;
            float slow = Clamp(1f - (Math.Abs(diff) - 0.35f) / 1.2f, 0f, 1f);
            if (lastLeg) slow = Math.Min(slow, Clamp(dist / 0.6f + 0.25f, 0f, 1f));
            want = _cfg.MoveSpeed * slow;
            // bước theo hướng mắt nhìn (quay dần nên đường đi cong mềm), sát điểm thì bước thẳng vào cho khỏi lượn quanh
            float hx = Math.Abs(diff) < 0.6f && dist < 0.8f ? (tx - PetX) / Math.Max(1e-3f, dist) : FaceX;
            float hy = Math.Abs(diff) < 0.6f && dist < 0.8f ? (ty - PetY) / Math.Max(1e-3f, dist) : FaceY;
            vx = hx * want;
            vy = hy * want;
        }

        private void Arrive()
        {
            Stop();
            Events.Add(new WalkEvent { Kind = WalkEventKind.Arrived, X = PetX, Y = PetY });
        }

        private void Repath()
        {
            if (_path == null || _path.Count < 2) return;
            float gx, gy;
            WalkItem it = _goalItem != 0 ? Find(_goalItem) : null;
            if (it != null)
            {
                gx = it.X;
                gy = it.Y;
            }
            else
            {
                gx = _path[_path.Count - 2];
                gy = _path[_path.Count - 1];
            }
            List<float> p = Map.FindPath(PetX, PetY, gx, gy);
            if (p == null || p.Count < 2)
            {
                Stop();
                return;
            }
            _path = p;
            _pathI = 0;
        }

        /// <summary>Quay hướng nhìn về `target` tối đa `maxStep` radian. Trả về độ lệch còn lại (trước khi quay).</summary>
        private float TurnToward(float target, float maxStepDeg)
        {
            float diff = Wrap(target - Yaw), step = maxStepDeg * Deg;
            Yaw = Wrap(Yaw + Clamp(diff, -step, step));
            return diff;
        }

        private void Remember()
        {
            _trail.Add(PetX);
            _trail.Add(PetY);
            if (_trail.Count > 80) _trail.RemoveRange(0, _trail.Count - 80);
        }

        // ================================================================== khám phá

        private void Explore()
        {
            if (WalkMap.Dist(PetX, PetY, _revealX, _revealY) >= 0.5f)
            {
                _revealX = PetX;
                _revealY = PetY;
                Fog.Reveal(PetX, PetY, WalkMap.RevealRadius);
                float[] ms = _cfg.Milestones;
                while (_milestones < ms.Length && Fog.Explored01 >= ms[_milestones] - 1e-4f)
                {
                    int m = _milestones++;
                    int coins = m < _cfg.MilestoneCoins.Length ? _cfg.MilestoneCoins[m] : 0;
                    Loot.Milestones.Add(m);
                    Loot.MilestoneCoins += coins;
                    Loot.Coins += coins;
                    Events.Add(new WalkEvent { Kind = WalkEventKind.Milestone, Value = m, X = PetX, Y = PetY });
                }
            }
            List<WalkLandmark> lms = Map.Landmarks;
            for (int i = 0; i < lms.Count; i++)
            {
                if (LandmarkFound(i)) continue;
                WalkLandmark lm = lms[i];
                if (WalkMap.Dist(PetX, PetY, lm.X, lm.Y) > lm.Reach) continue;
                _landmarks |= 1 << i;
                int coins = _cfg.LandmarkReward(Place);
                Loot.Landmarks.Add(i);
                Loot.LandmarkCoins += coins;
                Loot.Coins += coins;
                Loot.Found++;
                Events.Add(new WalkEvent { Kind = WalkEventKind.Landmark, Value = i, X = lm.X, Y = lm.Y });
            }
        }

        /// <summary>
        /// Điểm mốc chưa tìm thấy gần bé nhất (trong `range` mét): chỉ số, khoảng cách, hướng so với mắt bé nhìn
        /// (radian, 0 = ngay trước mặt, dương = bên phải). Không có: -1.
        /// </summary>
        public int NearestUnknown(float range, out float dist, out float bearing)
        {
            dist = float.MaxValue;
            bearing = 0f;
            int best = -1;
            List<WalkLandmark> lms = Map.Landmarks;
            for (int i = 0; i < lms.Count; i++)
            {
                if (LandmarkFound(i)) continue;
                float d = WalkMap.Dist(PetX, PetY, lms[i].X, lms[i].Y);
                if (d > range || d >= dist) continue;
                dist = d;
                best = i;
                bearing = Wrap((float)Math.Atan2(lms[i].X - PetX, lms[i].Y - PetY) - Yaw);
            }
            return best;
        }

        /// <summary>Hướng tới 1 điểm so với mắt bé (radian, 0 = trước mặt, dương = bên phải).</summary>
        public float BearingTo(float x, float y) => Wrap((float)Math.Atan2(x - PetX, y - PetY) - Yaw);

        // ================================================================== nhặt đồ

        private void Collect(float dt)
        {
            int sniffing = 0;
            foreach (WalkItem it in _items)
            {
                if (!it.Alive) continue;
                float d = WalkMap.Dist(it.X, it.Y, PetX, PetY);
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
                        QueueButterfly();
                        break;
                    case WalkItemKind.Friend:
                        if (!it.Seen && d <= _cfg.FriendSee)
                        {
                            it.Seen = true;
                            Emit(WalkEventKind.FriendArrived, it);
                        }
                        if (it.Met || it.Leaving || d > _cfg.FriendReach) break;
                        it.Met = true;
                        it.Seen = true;
                        it.StayLeft = _cfg.FriendFollow;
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
            Events.Add(new WalkEvent { Kind = WalkEventKind.Dug, Item = it.Id, ItemKind = it.Kind, Value = it.Value, Seed = it.SniffSeed, X = it.X, Y = it.Y });
        }

        // ================================================================== bướm + bạn nhỏ

        private void QueueButterfly()
        {
            for (int i = 0; i < _butterflyBack.Length; i++)
                if (_butterflyBack[i] <= 0f)
                {
                    _butterflyBack[i] = _cfg.ButterflyRespawn;
                    break;
                }
        }

        private void UpdateButterflies(float dt)
        {
            for (int i = 0; i < _butterflyBack.Length; i++)
            {
                if (_butterflyBack[i] <= 0f) continue;
                _butterflyBack[i] -= dt;
                if (_butterflyBack[i] <= 0f) SpawnButterfly(true);
            }
            float lim = Map.Half - 1f;
            foreach (WalkItem b in _items)
            {
                if (b.Kind != WalkItemKind.Butterfly || !b.Alive) continue;
                float ang = (float)Math.Atan2(b.VY, b.VX) + ((float)_rng.NextDouble() - 0.5f) * 3f * dt;
                float home = WalkMap.Dist(b.X, b.Y, b.HomeX, b.HomeY);
                if (home > 6f || Math.Abs(b.X) > lim || Math.Abs(b.Y) > lim)   // bay xa chỗ của mình: lượn về
                {
                    float back = (float)Math.Atan2(b.HomeY - b.Y, b.HomeX - b.X);
                    ang += Wrap(back - ang) * Math.Min(1f, 2f * dt);
                }
                b.VX = (float)Math.Cos(ang) * _cfg.ButterflySpeed;
                b.VY = (float)Math.Sin(ang) * _cfg.ButterflySpeed;
                b.X = Clamp(b.X + b.VX * dt, -lim, lim);
                b.Y = Clamp(b.Y + b.VY * dt, -lim, lim);
                if (WalkMap.Dist(b.X, b.Y, PetX, PetY) > _cfg.DespawnBeyond * 0.8f)   // bé đi xa rồi: bướm bay mất, mọc con khác gần bé
                {
                    b.Alive = false;
                    QueueButterfly();
                }
            }
        }

        private void SpawnFriend()
        {
            WalkLandmark home = Map.Landmarks[WalkLandmarks.FriendHome(Place)];
            float yaw = home.Yaw * Deg, fx = (float)Math.Sin(yaw), fy = (float)Math.Cos(yaw);
            float hx = home.X + fx * (home.Def.R + 0.8f), hy = home.Y + fy * (home.Def.R + 0.8f);
            if (!Map.Walkable(hx, hy))   // trước cửa nhà vướng: đứng chỗ trống gần nhà
            {
                List<float> p = Map.FindPath(Map.StartX, Map.StartY, home.X, home.Y);
                if (p != null && p.Count >= 2)
                {
                    hx = p[p.Count - 2];
                    hy = p[p.Count - 1];
                }
            }
            var f = new WalkItem { Id = _nextId++, Kind = WalkItemKind.Friend, Value = Place, X = hx, Y = hy, HomeX = hx, HomeY = hy };
            f.TargetX = hx;
            f.TargetY = hy;
            _items.Add(f);
        }

        private void UpdateFriend(float dt)
        {
            foreach (WalkItem f in _items)
            {
                if (f.Kind != WalkItemKind.Friend || !f.Alive) continue;
                float speed = _cfg.FriendSpeed;
                if (f.Met && !f.Leaving)
                {
                    f.StayLeft -= dt;
                    if (f.StayLeft <= 0f)   // đi cùng đủ rồi: về nhà
                    {
                        f.Leaving = true;
                        Emit(WalkEventKind.FriendLeft, f);
                    }
                    else   // đi cùng: chếch phía trước bên phải bé (nhìn bằng mắt bé vẫn thấy bạn); vướng thì đi theo vết chân bé
                    {
                        float sx = PetX + FaceX * 1.6f + FaceY * 0.6f, sy = PetY + FaceY * 1.6f - FaceX * 0.6f;
                        if (Map.Walkable(sx, sy) && Map.Clear(f.X, f.Y, sx, sy))
                        {
                            f.TargetX = sx;
                            f.TargetY = sy;
                        }
                        else FollowTrail(f, out f.TargetX, out f.TargetY);
                        speed = Math.Max(_cfg.FriendSpeed, Speed * 1.15f);
                    }
                }
                if (f.Leaving)
                {
                    f.TargetX = f.HomeX;
                    f.TargetY = f.HomeY;
                    speed = _cfg.FriendSpeed * 1.4f;
                    if (WalkMap.Dist(f.X, f.Y, f.HomeX, f.HomeY) < 0.3f || WalkMap.Dist(f.X, f.Y, PetX, PetY) > _cfg.DespawnBeyond)
                    {
                        f.Alive = false;   // về tới nhà (hoặc khuất xa): vào nhà
                        continue;
                    }
                }
                else if (!f.Met && WalkMap.Dist(f.X, f.Y, f.TargetX, f.TargetY) < 0.2f)
                    PickFriendTarget(f);
                float dx = f.TargetX - f.X, dy = f.TargetY - f.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float step = speed * (f.Met ? 1f : 0.6f) * dt;
                if (f.Met && !f.Leaving && dist < 0.15f) continue;
                if (dist <= step)
                {
                    f.X = f.TargetX;
                    f.Y = f.TargetY;
                }
                else
                {
                    f.X += dx / dist * step;
                    f.Y += dy / dist * step;
                    f.VX = dx / dist;
                    f.VY = dy / dist;
                }
                if (!f.Met || f.Leaving)
                {
                    float x = f.X, y = f.Y;
                    Map.Collide(ref x, ref y, 0.25f, false);
                    f.X = x;
                    f.Y = y;
                }
            }
        }

        /// <summary>Chỗ trên vết chân bé cách bé ~1,3 m (đi trước đó nên chắc chắn không vướng).</summary>
        private void FollowTrail(WalkItem f, out float tx, out float ty)
        {
            tx = f.X;
            ty = f.Y;
            float need = 1.3f;
            float px = PetX, py = PetY;
            for (int i = _trail.Count - 2; i >= 0; i -= 2)
            {
                float x = _trail[i], y = _trail[i + 1], d = WalkMap.Dist(px, py, x, y);
                if (d >= need)
                {
                    float k = need / d;
                    tx = px + (x - px) * k;
                    ty = py + (y - py) * k;
                    return;
                }
                need -= d;
                px = x;
                py = y;
                tx = x;
                ty = y;
            }
        }

        private void PickFriendTarget(WalkItem f)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float r = (float)Math.Sqrt(_rng.NextDouble()) * _cfg.FriendHomeRadius;
                float x = f.HomeX + (float)Math.Cos(a) * r, y = f.HomeY + (float)Math.Sin(a) * r;
                if (!Map.Walkable(x, y) || !Map.Clear(f.X, f.Y, x, y)) continue;
                f.TargetX = x;
                f.TargetY = y;
                return;
            }
            f.TargetX = f.HomeX;
            f.TargetY = f.HomeY;
        }

        // ================================================================== mọc đồ

        private int CountGround()
        {
            int n = 0;
            foreach (WalkItem it in _items)
                if (it.Alive && it.Kind <= WalkItemKind.Sniff) n++;
            return n;
        }

        /// <summary>Đồ trên đất xa bé quá thì tan (chỗ bé đang đi mới có đồ mới).</summary>
        private void Despawn()
        {
            foreach (WalkItem it in _items)
            {
                if (!it.Alive || it.Kind > WalkItemKind.Sniff || it.Sniff01 > 0f) continue;
                if (WalkMap.Dist(it.X, it.Y, PetX, PetY) > _cfg.DespawnBeyond) it.Alive = false;
            }
        }

        private void Spawn(bool announce, bool atStart)
        {
            float[] w = _cfg.ItemWeights;
            float total = 0f;
            for (int i = 0; i < w.Length && i <= (int)WalkItemKind.Sniff; i++) total += Math.Max(0f, w[i]);
            if (total <= 0f) return;
            double roll = _rng.NextDouble() * total;
            var kind = WalkItemKind.Flower;
            for (int i = 0; i < w.Length && i <= (int)WalkItemKind.Sniff; i++)
            {
                roll -= Math.Max(0f, w[i]);
                if (roll < 0)
                {
                    kind = (WalkItemKind)i;
                    break;
                }
            }
            var it = new WalkItem { Id = _nextId++, Kind = kind };
            switch (kind)
            {
                case WalkItemKind.Flower: it.Value = Place * WalkPlaces.FlowersPerPlace + _rng.Next(WalkPlaces.FlowersPerPlace); break;
                case WalkItemKind.Coin: it.Value = _rng.Range(_cfg.CoinMin, _cfg.CoinMax + 1) + PlaceBonus; break;
                case WalkItemKind.Seed: it.Value = RollCrop(); break;
                case WalkItemKind.Sniff:
                    it.SniffSeed = _rng.NextDouble() < _cfg.SniffSeedChance;
                    it.Value = it.SniffSeed ? RollCrop() : _rng.Range(_cfg.SniffCoinMin, _cfg.SniffCoinMax + 1) + PlaceBonus;
                    break;
            }
            if (!PlaceItem(it, atStart ? 2.5f : _cfg.SpawnMin, atStart ? 14f : _cfg.SpawnMax, atStart ? 0.85f : _cfg.AheadChance)) return;
            _items.Add(it);
            if (announce) Emit(WalkEventKind.Spawned, it);
        }

        /// <summary>Nơi càng xa nhà Coin càng nhiều: +0 / +1 / +1 / +2 / +2.</summary>
        private int PlaceBonus => (Place + 1) / 2;

        /// <summary>Hạt giống: nơi gần nhà chỉ có dâu tây / cà rốt, càng đi xa càng có hạt quý (việt quất, bí ngô).</summary>
        private int RollCrop() => _rng.Next(Math.Min(4, 2 + Place));

        private void SpawnButterfly(bool announce)
        {
            float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
            var b = new WalkItem { Id = _nextId++, Kind = WalkItemKind.Butterfly, VX = (float)Math.Cos(a + 2f), VY = (float)Math.Sin(a + 2f) };
            if (!PlaceItem(b, 3f, 10f, 0.6f)) return;
            b.HomeX = b.X;
            b.HomeY = b.Y;
            _items.Add(b);
            if (announce) Emit(WalkEventKind.Spawned, b);
        }

        /// <summary>Chỗ trống quanh bé (min..max mét, phần `ahead` ở phía trước mặt): đứng được, không trên cầu, không chồng lên đồ khác.</summary>
        private bool PlaceItem(WalkItem it, float min, float max, float ahead)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                float a = _rng.NextDouble() < ahead
                    ? Yaw + ((float)_rng.NextDouble() - 0.5f) * 2.4f   // ±69° trước mặt
                    : (float)(_rng.NextDouble() * Math.PI * 2.0);
                float r = min + (float)Math.Sqrt(_rng.NextDouble()) * Math.Max(0f, max - min);
                float x = PetX + (float)Math.Sin(a) * r, y = PetY + (float)Math.Cos(a) * r;
                if (!Map.Walkable(x, y) || Map.BridgeAt(x, y) >= 0) continue;
                bool clash = false;
                foreach (WalkItem o in _items)
                    if (o.Alive && WalkMap.Dist(x, y, o.X, o.Y) < 0.9f)
                    {
                        clash = true;
                        break;
                    }
                if (clash) continue;
                it.X = x;
                it.Y = y;
                return true;
            }
            return false;
        }

        private void Emit(WalkEventKind kind, WalkItem it) =>
            Events.Add(new WalkEvent { Kind = kind, Item = it.Id, ItemKind = it.Kind, Value = it.Value, Seed = it.SniffSeed, X = it.X, Y = it.Y });

        // ================================================================== tiện ích

        private const float Deg = (float)(Math.PI / 180.0);

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        private static float Wrap(float a)
        {
            while (a > Math.PI) a -= (float)(Math.PI * 2.0);
            while (a < -Math.PI) a += (float)(Math.PI * 2.0);
            return a;
        }
    }

    /// <summary>
    /// "Người chơi" tự động để test + cân bằng (Phase 17: đi khám phá): đang đứng đánh hơi thì đứng yên; thấy bạn nhỏ thì chạy tới chào;
    /// có đồ gần thì chạm đồ cho bé tự đi tới; không thì đi tìm điểm mốc chưa biết gần nhất, rồi tới chỗ sương mù chưa tan gần nhất.
    /// </summary>
    public sealed class WalkBot
    {
        private readonly SeededRandom _rng;
        private readonly float _skill;
        private readonly HashSet<int> _skipItems = new HashSet<int>();
        private readonly HashSet<int> _skipFog = new HashSet<int>();
        private float _plan, _dawdle;

        /// <param name="skill">0..1: người chơi càng giỏi càng ít la cà, chọn đường gọn hơn.</param>
        public WalkBot(float skill, ulong seed)
        {
            _skill = Math.Max(0f, Math.Min(1f, skill));
            _rng = new SeededRandom(seed, 19UL);
        }

        public void Act(WalkSimulation sim)
        {
            float dt = sim.Config.TickSeconds;
            _plan -= dt;
            if (_dawdle > 0f)   // la cà: đi lòng vòng 1 lúc
            {
                _dawdle -= dt;
                return;
            }
            if (sim.Sniffing != 0)
            {
                sim.Stop();
                return;
            }
            if (sim.AutoWalking && _plan > 0f) return;
            _plan = 3f;
            if (_rng.NextDouble() < (1f - _skill) * 0.25f)
            {
                _dawdle = 1f + (float)_rng.NextDouble() * 2f;
                sim.SetDrive(1f, ((float)_rng.NextDouble() - 0.5f) * 1.6f);
                return;
            }

            // 1. bạn nhỏ thấy rồi mà chưa chào
            WalkItem friend = sim.Friend;
            if (friend != null && !friend.Met && !friend.Leaving && Dist(friend.X, friend.Y, sim.PetX, sim.PetY) < 16f && sim.GoToItem(friend.Id)) return;

            // 2. đồ gần nhất trong 9 m (chỗ đánh hơi được ưu tiên hơn chút)
            WalkItem best = null;
            float bestScore = 9f;
            foreach (WalkItem it in sim.Items)
            {
                if (!it.Alive || it.Kind == WalkItemKind.Friend || _skipItems.Contains(it.Id)) continue;
                float d = Dist(it.X, it.Y, sim.PetX, sim.PetY) * (it.Kind == WalkItemKind.Sniff ? 0.8f : it.Kind == WalkItemKind.Butterfly ? 1.4f : 1f);
                if (d < bestScore)
                {
                    bestScore = d;
                    best = it;
                }
            }
            if (best != null)
            {
                if (sim.GoToItem(best.Id)) return;
                _skipItems.Add(best.Id);
            }

            // 3. điểm mốc chưa tìm thấy gần nhất
            int lm = sim.NearestUnknown(200f, out _, out _);
            if (lm >= 0)
            {
                WalkLandmark l = sim.Map.Landmarks[lm];
                if (sim.GoTo(l.X, l.Y)) return;
            }

            // 4. chỗ sương mù chưa tan gần nhất
            WalkMap map = sim.Map;
            int fogBest = -1;
            float fogD = float.MaxValue;
            for (int f = 0; f < map.FogN * map.FogN; f++)
            {
                if (!map.Explorable(f) || sim.Fog.Has(f) || _skipFog.Contains(f)) continue;
                float d = Dist(map.FogX(f), map.FogY(f), sim.PetX, sim.PetY);
                if (d < fogD)
                {
                    fogD = d;
                    fogBest = f;
                }
            }
            if (fogBest >= 0)
            {
                if (sim.GoTo(map.FogX(fogBest), map.FogY(fogBest))) return;
                _skipFog.Add(fogBest);
            }
            _dawdle = 1f;   // không còn gì để tìm: đi thẳng 1 lúc rồi tính tiếp
            sim.SetDrive(1f, ((float)_rng.NextDouble() - 0.5f));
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

        private static float Dist(float ax, float ay, float bx, float by) => WalkMap.Dist(ax, ay, bx, by);
    }

    /// <summary>Kết quả 1 lượt dạo (thẻ kết quả khi về nhà).</summary>
    public sealed class WalkResult
    {
        public int Place;
        public float Seconds;
        public float Meters;

        /// <summary>Tổng Coin (nhặt + đào + bạn tặng + điểm mốc + mốc khám phá + thưởng loài hoa mới).</summary>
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

        /// <summary>Khám phá (Phase 17): % trước / sau lượt này, điểm mốc mới tìm thấy, mốc % vừa đạt (+ Coin thưởng).</summary>
        public float ExploredBefore;
        public float ExploredAfter;
        public List<int> Landmarks = new List<int>();
        public int LandmarkCoins;
        public List<int> Milestones = new List<int>();
        public int MilestoneCoins;
        public int LandmarksFound;

        /// <summary>Các dòng của thẻ kết quả.</summary>
        public List<string> Lines()
        {
            WalkPlaceDef p = WalkPlaces.Def(Place);
            var lines = new List<string>();
            int before = (int)Math.Floor(ExploredBefore * 100f + 1e-3f), after = (int)Math.Floor(ExploredAfter * 100f + 1e-3f);
            lines.Add("Khám phá " + p.Name + ": " + after + "%" + (after > before ? " (+" + (after - before) + "%)" : "") +
                      " · điểm mốc " + LandmarksFound + "/" + WalkLandmarks.PerPlace);
            if (Landmarks.Count > 0)
            {
                var names = new List<string>();
                foreach (int i in Landmarks) names.Add(WalkLandmarks.Def(Place, i).Name);
                lines.Add("Tìm thấy: " + string.Join(", ", names) + " (+" + LandmarkCoins + " Coin)");
            }
            foreach (int m in Milestones)
                lines.Add(m >= 3 ? "Khám phá hết " + p.Name + "! (+" + MilestoneReward(m) + " Coin)"
                                 : "Mốc khám phá " + MilestonePercent(m) + "%: +" + MilestoneReward(m) + " Coin");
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

        private static readonly WalkConfig Defaults = new WalkConfig();

        private static int MilestonePercent(int m) =>
            m >= 0 && m < Defaults.Milestones.Length ? (int)Math.Round(Defaults.Milestones[m] * 100f) : 100;

        private int MilestoneReward(int m) => m >= 0 && m < Defaults.MilestoneCoins.Length ? Defaults.MilestoneCoins[m] : 0;
    }

    /// <summary>
    /// Đi dạo cùng bé (Phase 12.4, C# thuần) — chơi thư giãn cho người thích chăm bé, không đánh nhau:
    /// 5 nơi đi dạo mở dần theo tình thân, mỗi ngày tối đa vài lượt. Về nhà: Coin vào ví, hạt vào vườn rau, hoa ép vào sổ
    /// (loài mới thêm Coin), bạn nhỏ vào danh bạ của bé, bé vui + điểm Tốc độ (đi nhiều = tập chạy), tình thân + nhiệm vụ ngày.
    /// Phase 17: mỗi nơi là 1 bản đồ khám phá — sương mù đã xua, điểm mốc đã tìm, mốc % đã thưởng đều lưu lại (thú mất vẫn giữ).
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

        /// <summary>Bắt đầu 1 lượt dạo (mang theo bản đồ đã khám phá của nơi đó). Không được thì null (xem <see cref="CanStart"/>).</summary>
        public WalkSession Start(int place, ulong seed) =>
            CanStart(place, out _) ? new WalkSession(this, new WalkSimulation(place, seed, _cfg, SavedFog(place), LandmarkMask(place), MilestonesDone(place))) : null;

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

        // ---- bản đồ khám phá (Phase 17) ----

        private string SavedFog(int place)
        {
            WalkData w = _pets.Walk;
            return w != null && place >= 0 && place < w.Explored.Count ? w.Explored[place] : null;
        }

        /// <summary>Sương mù đã xua ở nơi này (bản sao để vẽ bản đồ / sổ tay).</summary>
        public WalkFog Fog(int place) => new WalkFog(WalkMap.For(place), SavedFog(place));

        /// <summary>% khám phá của 1 nơi (0..1). Nơi chưa đi lần nào: 0, khỏi dựng bản đồ.</summary>
        public float Explored01(int place) =>
            place >= 0 && place < WalkPlaces.Count && !string.IsNullOrEmpty(SavedFog(place)) ? Fog(place).Explored01 : 0f;

        /// <summary>Điểm mốc đã tìm thấy ở nơi này (bit i = điểm mốc i).</summary>
        public int LandmarkMask(int place)
        {
            WalkData w = _pets.Walk;
            return w != null && place >= 0 && place < w.Landmarks.Count ? w.Landmarks[place] : 0;
        }

        public bool LandmarkFound(int place, int index) => (LandmarkMask(place) & (1 << index)) != 0;

        public int LandmarksFound(int place)
        {
            int mask = LandmarkMask(place), n = 0;
            for (int i = 0; i < WalkLandmarks.PerPlace; i++)
                if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        /// <summary>Tổng điểm mốc đã tìm thấy ở mọi nơi.</summary>
        public int LandmarksTotal
        {
            get
            {
                int n = 0;
                for (int p = 0; p < WalkPlaces.Count; p++) n += LandmarksFound(p);
                return n;
            }
        }

        public int MilestonesDone(int place)
        {
            WalkData w = _pets.Walk;
            return w != null && place >= 0 && place < w.Milestones.Count ? w.Milestones[place] : 0;
        }

        /// <summary>Về nhà: cộng hết phần thưởng, ghi sổ (hoa, bạn nhỏ, bản đồ đã khám phá), báo tình thân + nhiệm vụ ngày.</summary>
        internal WalkResult Apply(WalkSimulation sim)
        {
            WalkLoot loot = sim.Loot;
            var r = new WalkResult
            {
                Place = sim.Place, Seconds = sim.Time, Meters = sim.Meters, Berries = loot.Berries, Butterflies = loot.Butterflies,
                Sniffs = loot.Sniffs, FriendMet = loot.FriendMet, Found = loot.Found, ExploredBefore = sim.ExploredBefore01,
                ExploredAfter = sim.Explored01, LandmarkCoins = loot.LandmarkCoins, MilestoneCoins = loot.MilestoneCoins,
                LandmarksFound = sim.LandmarksFound,
            };
            r.Landmarks.AddRange(loot.Landmarks);
            r.Milestones.AddRange(loot.Milestones);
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
            Grow(w.Places, sim.Place, 0);
            w.Places[sim.Place]++;

            // bản đồ: gộp sương đã xua, điểm mốc, mốc khám phá (chỉ tăng, không bao giờ mất)
            Grow(w.Explored, sim.Place, null);
            var saved = new WalkFog(sim.Map, w.Explored[sim.Place]);
            saved.Merge(sim.Fog);
            w.Explored[sim.Place] = saved.Save();
            Grow(w.Landmarks, sim.Place, 0);
            w.Landmarks[sim.Place] |= sim.LandmarkMask;
            Grow(w.Milestones, sim.Place, 0);
            w.Milestones[sim.Place] = Math.Max(w.Milestones[sim.Place], sim.MilestonesDone);

            // kỷ niệm: lần đầu đi dạo / lần đầu tới nơi này / điểm mốc mới / khám phá hết 1 nơi
            bool firstWalk = !MemoryLog.Has(b, MemoryKind.FirstWalk);
            bool firstHere = !MemoryLog.Has(b, MemoryKind.FirstWalk, sim.Place) && !MemoryLog.Has(b, MemoryKind.NewPlace, sim.Place);
            r.NewPlace = firstHere;
            if (firstWalk) MemoryLog.Record(_pets, _bus, now, MemoryKind.FirstWalk, sim.Place, sim.Def.Name);
            else if (firstHere) MemoryLog.Record(_pets, _bus, now, MemoryKind.NewPlace, sim.Place, sim.Def.Name);
            foreach (int i in loot.Landmarks)
                MemoryLog.Record(_pets, _bus, now, MemoryKind.NewLandmark, sim.Place * 10 + i,
                                 WalkLandmarks.Def(sim.Place, i).Name + " ở " + sim.Def.Name, true);
            if (loot.Milestones.Contains(_cfg.Milestones.Length - 1))
                MemoryLog.Record(_pets, _bus, now, MemoryKind.Explored, sim.Place, sim.Def.Name, true);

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
                _evo.Live(LifeActivity.Move, sim.Meters / 100f);
            }
            _pets.Save();
            _log?.Info("[PawAI] Đi dạo " + sim.Def.Name + ": " + r.Found + " món, " + r.Coins + " Coin, " + r.Meters.ToString("0") + " m, khám phá " +
                       (r.ExploredAfter * 100f).ToString("0") + "%");
            _bus.Publish(new BondMoment(BondSource.Walk, "đi dạo " + sim.Def.Name));
            _bus.Publish(new WalkDone(sim.Place, r.Found, r.Landmarks.Count));
            return r;
        }

        /// <summary>Nới danh sách lưu cho đủ chỗ (file lưu cũ / nơi mới mở).</summary>
        private static void Grow<T>(List<T> list, int index, T fill)
        {
            while (list.Count <= index) list.Add(fill);
        }
    }

    /// <summary>1 lượt đi dạo đang diễn ra: chạy WalkSimulation theo thời gian thật, về nhà thì cộng thưởng (1 lần).</summary>
    public sealed class WalkSession
    {
        private readonly WalkService _svc;
        private readonly List<WalkEvent> _out = new List<WalkEvent>();
        private float _acc;

        internal WalkSession(WalkService svc, WalkSimulation sim)
        {
            _svc = svc;
            Sim = sim;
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

        /// <summary>Đi theo hướng trên bản đồ (bot / test).</summary>
        public void Move(float x, float y)
        {
            if (!Finished) Sim.SetMove(x, y);
        }

        /// <summary>Cần điều khiển kiểu mắt bé: forward = đi tới / lùi, turn = xoay.</summary>
        public void Drive(float forward, float turn)
        {
            if (!Finished) Sim.SetDrive(forward, turn);
        }

        public bool GoTo(float x, float y) => !Finished && Sim.GoTo(x, y);

        public bool GoToItem(int id) => !Finished && Sim.GoToItem(id);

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
