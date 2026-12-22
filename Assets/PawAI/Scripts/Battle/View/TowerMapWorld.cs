using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Battle.View
{
    /// <summary>Cách App dựng nhân vật đứng trên tháp (bé mình, đối thủ của 1 tầng).</summary>
    public sealed class TowerMapCast
    {
        public Func<Transform, HunterView> Mine;

        /// <summary>Tên bé (viên nhỏ trên đầu bé); null = không hiện.</summary>
        public string Name;

        /// <summary>Đối thủ là bé nhiễm bóng (quái thì bản đồ tự dựng).</summary>
        public Func<Transform, TowerFloor, HunterView> Foe;
    }

    /// <summary>
    /// Cảnh 3D của bản đồ Leo tháp (GDD G63; Dat 22/12: "làm kiểu 3D hơn"): tháp đá <see cref="TowerSpire"/> đứng yên, máy quay bay vòng quanh theo tầng đang xem,
    /// đèn + trời + đảo xa xoay theo máy quay nên nhìn như tháp xoay. Bé đứng ở tầng cao nhất đã qua, đối thủ đứng chờ trên bệ của tầng.
    ///  * Chỉ giữ khối đang xem ±1; lưới dựng ở luồng nền, đẩy lên máy vẽ mỗi khung hình 1 lưới nên không giật.
    ///  * Mỗi khối tầng 1 bản vật liệu riêng (2 khối màu khác nhau cùng hiện); tầng khóa tối đi bằng 1 số _LitFloor, sáng dần khi qua tầng.
    /// Hiệu ứng (hạt sáng, sét, pháo hoa, bé nhảy lên tầng) ở TowerMapWorldFx. TowerMap (giao diện) tính máy quay rồi gọi <see cref="Frame"/>.
    /// </summary>
    public sealed partial class TowerMapWorld : MonoBehaviour
    {
        /// <summary>Tháp dựng xa vườn: máy quay nhìn tháp thì vườn nằm ngoài tầm nhìn xa.</summary>
        public static readonly Vector3 Origin = new Vector3(0f, 0f, -900f);

        private const float Far = 260f;
        private const int BaseId = -1, RoofId = TowerSpireMath.Blocks;
        private static readonly NVec3 MoteBox = new NVec3(15f, 17f, 15f);

        /// <summary>1 đoạn tháp (khối tầng, chân tháp -1, chóp tháp 10) đang giữ.</summary>
        private sealed class Block
        {
            public int Id;
            public Task<Built> Job;
            public GameObject Root, Rig;
            public Material Stone, Cloth, FarStone, FarCloth, Halo, Falls, Gate;
            public Queue<Action> Todo;
            public float Glow;   // quầng đèn hiện dần sau khi khối lên hình
            public bool Failed;

            public bool Ready => Todo != null && Todo.Count == 0;
        }

        /// <summary>Kết quả của luồng nền: các lưới của 1 đoạn tháp, đá đã cắt lát theo độ cao (lát ngoài khung thì máy khỏi vẽ).</summary>
        private sealed class Built
        {
            public List<MeshData> Stone;
            public TowerSpirePart Part;
        }

        private TowerService _tower;
        private TowerMapCast _cast;
        private BattleElement _mine;
        private SpireFloor[] _floors;
        private TowerRig _rig;
        private Camera _cam;
        private bool _low;
        private readonly Dictionary<int, Block> _blocks = new Dictionary<int, Block>();
        private readonly List<int> _drop = new List<int>();
        private Transform _far, _sky;
        private Material _heaven, _gold;
        private MeshRenderer _heavenView;
        private int _heavenBlock = -1, _moteBlock = -1;
        private float _heavenK, _moteK, _clock, _at, _speed, _lag, _az, _litTo;
        private readonly Material[] _motes = new Material[2];
        private TowerCam _view;

        /// <summary>Khối đang xem đã lên hình (chưa thì TowerMap còn che màn mở đầu).</summary>
        public bool Loaded => _blocks.TryGetValue(Home, out Block b) && (b.Ready || b.Failed);

        /// <summary>Còn khối đang dựng ở luồng nền hoặc chờ đẩy lưới (công cụ xem trước đợi hết mới chụp).</summary>
        public static bool Pending { get; private set; }

        private int Home => TowerSpireMath.BlockOf(Mathf.RoundToInt(_at));

        /// <summary>Dựng cảnh; thiếu shader / lỗi → null, TowerMap tự vẽ nền phẳng.</summary>
        public static TowerMapWorld Create(Transform parent, TowerService tower, BattleElement mine, TowerMapCast cast, float at)
        {
            Camera cam = Camera.main;
            if (cam == null || !TowerMats.Ready) return null;
            var go = new GameObject("TowerWorld");
            go.transform.SetParent(parent, false);
            go.transform.position = Origin;
            var w = go.AddComponent<TowerMapWorld>();
            try
            {
                w.Build(cam, tower, mine, cast, at);
                return w;
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Dựng tháp 3D lỗi, bản đồ dùng nền phẳng. " + e);
                w.Release();
                Destroy(go);
                return null;
            }
        }

        private void Build(Camera cam, TowerService tower, BattleElement mine, TowerMapCast cast, float at)
        {
            _tower = tower;
            _mine = mine;
            _cast = cast ?? new TowerMapCast();
            _at = at;
            _litTo = tower.NextFloor;
            _low = TowerMats.LowEnd;
            _floors = new SpireFloor[TowerSpireMath.Floors + 1];
            for (int f = 1; f < _floors.Length; f++) _floors[f] = Info(f);
            _cam = cam;
            _rig = new TowerRig(cam);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = Far;

            _far = new GameObject("Far").transform;
            _far.SetParent(transform, false);
            _sky = new GameObject("Sky").transform;
            _sky.SetParent(transform, false);
            Material dome = SceneryUnity.Mat(SceneryMat.Sky);
            TowerMats.Spawn(TowerSpire.Backdrop(), _sky, "Backdrop", _ => dome, ShadowCastingMode.Off);
            _heaven = TowerMats.Flow(3, 0f);
            _gold = TowerMats.Motes();
            TowerMats.SpawnMotes(transform, _gold, 26, 9);
            for (int i = 0; i < _motes.Length; i++)
            {
                _motes[i] = TowerMats.Motes();
                TowerMats.SpawnMotes(transform, _motes[i], _low ? 110 : 260, 3 + i);
            }
            BuildFx();
            Want(Home);
        }

        /// <summary>Điều bộ dựng cần biết về 1 tầng (đọc trước ở luồng chính, luồng nền chỉ đọc bản sao này).</summary>
        private SpireFloor Info(int floor)
        {
            TowerFloor f = TowerBook.Get(floor);
            BattleElement e = f.Monster ? MonsterBook.Get(f.MonsterKind).Weak : TowerFights.FoeElementFor(f, _mine);
            return new SpireFloor
            {
                State = (SpireState)(int)TowerMapModel.StateOf(_tower, floor),
                Kind = f.Boss ? SpireKind.Boss : f.Elite ? SpireKind.Elite : f.Kind == TowerFloorKind.Trial ? SpireKind.Trial : SpireKind.Normal,
                Tint = f.Monster || e == BattleElement.None ? null : TowerLooks.ElementHex(e),
            };
        }

        // ------------------------------------------------------------------ nạp / bỏ khối

        private void Want(int home)
        {
            for (int b = home - 1; b <= home + 1; b++) Need(b);
            _drop.Clear();
            foreach (KeyValuePair<int, Block> kv in _blocks)
                if (Mathf.Abs(kv.Key - home) > 1 && (kv.Value.Job == null || kv.Value.Job.IsCompleted)) _drop.Add(kv.Key);
            foreach (int id in _drop)
            {
                Free(_blocks[id]);
                _blocks.Remove(id);
            }
        }

        private void Need(int id)
        {
            if (id < BaseId || id > RoofId || _blocks.ContainsKey(id)) return;
            SpireFloor[] floors = _floors;
            int slices = id == BaseId || id == RoofId ? 1 : TowerSpire.Slices;
            _blocks[id] = new Block { Id = id, Job = Task.Run(() => Make(id, floors, slices)) };
        }

        private static Built Make(int id, SpireFloor[] floors, int slices)
        {
            SpireFloor Of(int f) => floors[Math.Max(1, Math.Min(floors.Length - 1, f))];
            TowerSpirePart p = id == BaseId ? TowerSpire.Base(Of) : id == RoofId ? TowerSpire.Roof(Of) : TowerSpire.Block(id, Of);
            return new Built { Part = p, Stone = TowerSpire.Slice(p.Stone, slices) };
        }

        /// <summary>Nhận khối dựng xong từ luồng nền, mỗi khung hình đẩy 1 lưới lên máy vẽ (khối đang xem lần đầu thì đẩy hết ngay).</summary>
        private void Pump(float dt)
        {
            bool first = !Loaded, sent = false;
            Pending = false;
            foreach (Block b in _blocks.Values)
            {
                Pending |= !b.Ready && !b.Failed;
                if (b.Todo == null && b.Job.IsCompleted && !b.Failed)
                {
                    if (b.Job.IsFaulted || b.Job.IsCanceled)
                    {
                        b.Failed = true;
                        Debug.LogError("[PawAI] Dựng khối tháp " + b.Id + " lỗi: " + b.Job.Exception);
                        continue;
                    }
                    Prepare(b, b.Job.Result);
                    b.Job = null;
                }
                if (b.Todo == null) continue;
                while (b.Todo.Count > 0 && (!sent || first && b.Id == Home))
                {
                    b.Todo.Dequeue()();
                    sent = true;
                }
                if (!b.Ready) continue;
                b.Glow = Mathf.MoveTowards(b.Glow, 1f, dt * 2.5f);
                Light(b);
            }
        }

        private void Prepare(Block b, Built made)
        {
            int theme = Mathf.Clamp(b.Id, 0, TowerSpireMath.Blocks - 1);
            TowerArenaLook look = TowerArenaLook.Of(theme);
            b.Root = new GameObject("Block" + b.Id);
            b.Root.transform.SetParent(transform, false);
            b.Rig = new GameObject("Far" + b.Id);
            b.Rig.transform.SetParent(_far, false);
            Material Stone(bool cloth)
            {
                Material m = TowerMats.Stone(cloth);
                m.SetFloat("_OwnGlow", 1f);
                m.SetVector("_GlowA", TowerMats.V(TowerArenaLook.Linear(look.GlowA, look.PowerA)));
                m.SetVector("_GlowB", TowerMats.V(TowerArenaLook.Linear(look.GlowB, Mathf.Max(1.2f, look.PowerB))));
                m.SetVector("_LockTint", TowerMats.V(TowerSpire.LockTint));
                m.SetFloat("_LitFloor", 100f);
                return m;
            }
            b.Stone = Stone(false);
            b.Cloth = Stone(true);
            b.FarStone = Stone(false);
            b.FarCloth = Stone(true);
            b.Halo = TowerMats.Flow(3, 0f);
            b.Gate = TowerMats.Flow(2, 0.12f);
            TowerMats.Colors(b.Gate, TowerArenaLook.Linear("#FF5A6E", 1.9f), TowerArenaLook.Linear("#B0203C", 0.8f), TowerArenaLook.Linear("#1A0A16"));
            b.Falls = TowerMats.Flow(5);
            TowerSpire.FallColors(theme, out NVec4 hot, out NVec4 mid, out NVec4 dark);
            TowerMats.Colors(b.Falls, hot, mid, dark);

            Transform root = b.Root.transform, rig = b.Rig.transform;
            b.Todo = new Queue<Action>();
            ShadowCastingMode cast = _low ? ShadowCastingMode.Off : ShadowCastingMode.On;
            foreach (MeshData s in made.Stone)
                b.Todo.Enqueue(() =>
                {
                    MeshRenderer r = TowerMats.Spawn(s, root, "Stone", k => k == SceneryMat.Solid ? b.Stone : b.Cloth, cast);
                    if (r != null) r.receiveShadows = true;
                });
            TowerSpirePart p = made.Part;
            b.Todo.Enqueue(() =>
            {
                TowerMats.Spawn(p.Falls, root, "Falls", _ => b.Falls, ShadowCastingMode.Off);
                TowerMats.Spawn(p.Gate, root, "Gate", _ => b.Gate, ShadowCastingMode.Off);
                TowerMats.Spawn(p.Halo, root, "Halo", _ => b.Halo, ShadowCastingMode.Off);
            });
            b.Todo.Enqueue(() =>
            {
                TowerMats.Spawn(p.Far, rig, "Islands", k => k == SceneryMat.Solid ? b.FarStone : b.FarCloth, ShadowCastingMode.Off);
                TowerMats.Spawn(p.Cloud, rig, "Clouds", _ => SceneryUnity.CloudMat, ShadowCastingMode.Off);
            });
        }

        /// <summary>Đèn của khối theo tầng đang mở (`_litTo` chạy dần khi vừa qua tầng).</summary>
        private void Light(Block b)
        {
            float lit = b.Id < 0 || b.Id >= RoofId ? 100f : Mathf.Clamp(_litTo - b.Id * TowerSpireMath.PerBlock, 0f, 100f);
            b.Stone.SetFloat("_LitFloor", lit);
            b.Cloth.SetFloat("_LitFloor", lit);
            // vừa qua tầng, cửa tầng kế chưa sáng: quầng đèn của khối dịu xuống rồi bừng lên cùng sóng sáng
            bool here = b.Id == TowerSpireMath.BlockOf(_tower.NextFloor);
            float open = here ? Mathf.Lerp(0.45f, 1f, 1f - Mathf.Clamp01(_tower.NextFloor - _litTo)) : 1f;
            b.Halo.SetFloat("_Level", b.Glow * open);
            b.Gate.SetFloat("_Level", Mathf.Lerp(0.12f, 1f, lit - (TowerSpireMath.PerBlock - 1f)) * b.Glow);
        }

        private void Free(Block b)
        {
            foreach (GameObject g in new[] { b.Root, b.Rig })
            {
                TowerMats.FreeMeshes(g);
                if (g != null) Destroy(g);
            }
            foreach (Material m in new[] { b.Stone, b.Cloth, b.FarStone, b.FarCloth, b.Halo, b.Falls, b.Gate })
                if (m != null) Destroy(m);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        /// <summary>
        /// TowerMap gọi mỗi LateUpdate: đặt máy quay, trời, đèn, nạp khối quanh tầng `at`, chạy nhân vật + hiệu ứng. `speed` = tốc độ cuộn (tầng / giây).
        /// </summary>
        public void Frame(in TowerCam cam, float at, float speed, float dt)
        {
            _clock += dt;
            _view = cam;
            _at = at;
            _speed = speed;
            int home = Home;
            Want(home);
            Pump(dt);

            NVec3 f = cam.Forward;
            _az = Mathf.Atan2(-f.Z, -f.X);
            Quaternion heading = Quaternion.LookRotation(new Vector3(f.X, 0f, f.Z));
            Vector3 eye = Origin + TowerMats.V(cam.Eye);
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(eye + _shakeAt, Quaternion.LookRotation(TowerMats.V(f)));
                _cam.fieldOfView = cam.Fov;
            }
            _sky.SetPositionAndRotation(eye, heading);
            // đảo xa trễ theo nhịp cuộn 1 chút: thấy tháp xoay giữa không trung
            _lag = Mathf.Lerp(_lag, Mathf.Clamp(speed * 1.1f, -5f, 5f), 1f - Mathf.Exp(-dt * 3f));
            _far.SetPositionAndRotation(Origin, heading * Quaternion.Euler(0f, _lag + Mathf.Sin(_clock * 0.12f) * 1.2f, 0f));

            float dist = Mathf.Sqrt(cam.Eye.X * cam.Eye.X + cam.Eye.Z * cam.Eye.Z);
            SpireLook l = SpireLook.At(at, dist);
            _rig.Apply(new TowerAir
            {
                Sun = l.Sun, SunDir = l.SunDir(_az), Shadow = l.Shadow, AmbSky = l.AmbSky, AmbSide = l.AmbSide, AmbGround = l.AmbGround, Fog = l.Fog, FogStart = l.FogStart,
                FogEnd = l.FogEnd, SkyTop = l.SkyTop, SkyLow = l.SkyLow, Cloud = l.Cloud, Night = l.Night, Wind = l.Wind, GlowA = default, GlowB = default, Mist = l.Mist,
                MistRange = new NVec3(TowerSpireMath.Height(at) - TowerSpire.MistDrop, TowerSpire.MistDepth, 0.9f),
            }, _flash);
            TickHeaven(home, dt);
            TickMotes(home, dt);
            TickFx(dt);
        }

        /// <summary>Trăng, sao, sao băng, chớp xa theo khối: tắt dần, đổi lưới, sáng dần.</summary>
        private void TickHeaven(int home, float dt)
        {
            if (home != _heavenBlock)
            {
                _heavenK = _heavenBlock < 0 ? 0f : Mathf.MoveTowards(_heavenK, 0f, dt * 3f);
                if (_heavenK <= 0f)
                {
                    if (_heavenView != null)
                    {
                        TowerMats.FreeMeshes(_heavenView.gameObject);
                        Destroy(_heavenView.gameObject);
                    }
                    _heavenView = TowerMats.Spawn(TowerSpire.Heaven(home), _sky, "Heaven", _ => _heaven, ShadowCastingMode.Off);
                    _heavenBlock = home;
                }
            }
            else _heavenK = Mathf.MoveTowards(_heavenK, 1f, dt * 1.6f);
            _heaven.SetFloat("_Level", _heavenK);
        }

        /// <summary>Hạt bay quanh tháp theo chủ đề (đổi chủ đề thì thưa dần rồi dày lại) + bụi vàng ở tầng đang tới lượt.</summary>
        private void TickMotes(int home, float dt)
        {
            if (home != _moteBlock)
            {
                _moteK = _moteBlock < 0 ? 0f : Mathf.MoveTowards(_moteK, 0f, dt * 2.5f);
                if (_moteK <= 0f) _moteBlock = home;
            }
            else _moteK = Mathf.MoveTowards(_moteK, 1f, dt * 1.2f);
            NVec3 at = TowerMats.N(Origin) + new NVec3(0f, TowerSpireMath.Height(_at) + 0.5f, 0f) + TowerSpireMath.Dir(_az) * 2.5f;
            MoteLayer[] layers = TowerMotes.Of(Mathf.Max(0, _moteBlock));
            for (int i = 0; i < _motes.Length; i++) TowerMats.SetMotes(_motes[i], layers[i], at, MoteBox, 4f, _moteK);
            NVec3 now = TowerMats.N(Origin) + TowerSpireMath.Spot(_tower.NextFloor) + new NVec3(0f, 1.1f, 0f);
            TowerMats.SetMotes(_gold, TowerMotes.Gold, now, new NVec3(1.9f, 2.6f, 1.9f), 0f, _litTo >= _tower.NextFloor - 0.01f ? 1f : 0f);
        }

        // ------------------------------------------------------------------ đóng

        /// <summary>Trả đèn, trời, máy quay NGAY (màn đấu mở liền sau đó sẽ nhớ trạng thái camera lúc này).</summary>
        public void Release()
        {
            _rig?.Restore();
            _rig = null;
            _cam = null;
        }

        private void OnDestroy()
        {
            Release();
            foreach (Block b in _blocks.Values) Free(b);
            _blocks.Clear();
            FreeFx();
            if (_sky != null) TowerMats.FreeMeshes(_sky.gameObject);
            foreach (Material m in new[] { _heaven, _gold, _motes[0], _motes[1] })
                if (m != null) Destroy(m);
        }
    }
}
