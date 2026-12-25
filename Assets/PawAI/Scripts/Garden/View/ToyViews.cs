using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.AI;
using NVec2 = System.Numerics.Vector2;
using PawAI.Pet.View;

namespace PawAI.Garden.View
{
    /// <summary>Đánh dấu đồ chơi chạm được (router đọc Kind; bong bóng thì kèm Bubble).</summary>
    public sealed class ToyHandle : MonoBehaviour
    {
        public ToyKind Kind;
        public BubbleView Bubble;

        /// <summary>Đồ chơi đứng yên (chậu lông vũ, máy bong bóng): khoét NavMesh để bé đi vòng qua, không đi xuyên.</summary>
        public static void Block(GameObject go, Vector3 center, Vector3 size)
        {
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box;
            o.center = center;
            o.size = size;
            o.carving = true;
            o.carveOnlyStationary = true;
        }
    }

    /// <summary>
    /// Bóng cao su (Phase 8.3): có vật lý thật — vuốt để ném (hướng + lực theo ngón tay), nảy, lăn, đụng hàng rào / cây bật lại.
    /// Bé ngậm thì bóng bám theo miệng bé. Bay ra ngoài vườn thì tự về chỗ cũ.
    /// </summary>
    public sealed class BallView : MonoBehaviour
    {
        private const float Radius = 0.08f;   // cỡ bóng đồ chơi của mèo (Dat 11/12: bóng cũ 0,16 m to quá so với bé)
        private Rigidbody _rb;
        private SphereCollider _body;
        private bool _held;
        private Func<Vector3> _carry;
        private readonly List<Vector3> _trailPos = new List<Vector3>();
        private readonly List<float> _trailT = new List<float>();
        private Vector3 _home;
        private float _bounceCd;

        public bool Held => _held;
        public bool Free => !_held && _carry == null;
        public Collider Body => _body;
        public float Speed => _rb != null && !_rb.isKinematic ? _rb.linearVelocity.magnitude : 0f;
        public Vector3 Ground => new Vector3(transform.position.x, 0f, transform.position.z);

        /// <summary>Vận tốc lăn trên mặt đất (bỏ phần lên xuống).</summary>
        public Vector3 GroundVelocity => _rb != null && !_rb.isKinematic ? new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z) : Vector3.zero;

        /// <summary>Chỗ bóng sẽ lăn tới sau `seconds` giây (bóng lăn chậm dần, ước lượng thẳng hướng, hãm bớt 30%).</summary>
        public Vector3 GroundAhead(float seconds) => Ground + GroundVelocity * (seconds * 0.7f);

        /// <summary>Đang nổi trên mặt hồ (rơi xuống nước, chưa ai vớt).</summary>
        public bool Floating => _wet && Free;

        public static BallView Create(Transform parent, Vector3 home)
        {
            var go = new GameObject("Ball");
            go.transform.SetParent(parent, false);
            go.transform.position = home + Vector3.up * Radius;
            var v = go.AddComponent<BallView>();
            v._home = home;
            if (PropModels.Mount("Toy_Ball", go.transform) == null)   // model ngoài Resources/Garden/Props/Toy_Ball (lăn theo vật lý của bóng)
            {
                Prim.Make(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * Radius * 2f, Prim.Hex("#E8483B"), smoothness: 0.55f);
                Prim.Make(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(Radius * 2.04f, 0.018f, Radius * 2.04f), Color.white, smoothness: 0.5f);
                Prim.Make(PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(Radius * 2.04f, 0.018f, Radius * 2.04f), Prim.Hex("#FFD23F"),
                          smoothness: 0.5f, rotation: Quaternion.Euler(90f, 0f, 0f));
            }
            v._body = go.AddComponent<SphereCollider>();
            v._body.radius = Radius;
            v._body.sharedMaterial = new PhysicsMaterial("PawAIBall")
            {
                bounciness = 0.6f, dynamicFriction = 0.45f, staticFriction = 0.5f, bounceCombine = PhysicsMaterialCombine.Maximum,
            };
            var touch = new GameObject("Touch").AddComponent<SphereCollider>();   // vùng chạm to hơn bóng (trigger: không va chạm vật lý)
            touch.transform.SetParent(go.transform, false);
            touch.radius = 0.42f;
            touch.isTrigger = true;
            go.AddComponent<ToyHandle>().Kind = ToyKind.Ball;
            v._rb = go.AddComponent<Rigidbody>();
            v._rb.mass = 0.25f;
            v._rb.linearDamping = 0.2f;
            v._rb.angularDamping = 0.6f;
            v._rb.interpolation = RigidbodyInterpolation.Interpolate;
            v._rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return v;
        }

        /// <summary>Ngón tay nhấc bóng lên.</summary>
        public void Grab()
        {
            _held = true;
            _carry = null;
            SetKinematic(true);
            _trailPos.Clear();
            _trailT.Clear();
        }

        /// <summary>Bóng theo ngón tay (cao 0,55 m trên mặt đất), ghi lại vị trí 0,15 giây gần nhất để tính lực ném.</summary>
        public void Hold(Vector3 ground)
        {
            if (!_held) return;
            transform.position = Vector3.Lerp(transform.position, ground + Vector3.up * 0.55f, 0.6f);
            _trailPos.Add(transform.position);
            _trailT.Add(Time.time);
            while (_trailT.Count > 0 && Time.time - _trailT[0] > 0.15f)
            {
                _trailPos.RemoveAt(0);
                _trailT.RemoveAt(0);
            }
        }

        /// <summary>Thả tay: bóng bay theo hướng + tốc độ ngón tay lúc thả (vuốt nhanh = ném xa), vòng lên cao 1 chút.</summary>
        public void Throw()
        {
            if (!_held) return;
            _held = false;
            SetKinematic(false);
            Vector3 v = Vector3.zero;
            int n = _trailPos.Count;
            if (n >= 2) v = (_trailPos[n - 1] - _trailPos[0]) / Mathf.Max(0.02f, _trailT[n - 1] - _trailT[0]);
            v.y = 0f;
            v *= 1.4f;
            float sp = v.magnitude;
            if (sp > 11f) v *= 11f / sp;
            sp = Mathf.Min(sp, 11f);
            v.y = 2f + sp * 0.3f;
            _rb.linearVelocity = v;
            _rb.angularVelocity = new Vector3(v.z, 0f, -v.x) * 3f;   // lăn theo hướng ném
            Sfx.PlayVaried(SoundId.Throw, Mathf.Clamp01(0.25f + sp * 0.04f));
        }

        /// <summary>Chạm vào bóng: đá nhẹ ra xa khỏi `from` (thường là chỗ bé đứng).</summary>
        public void Kick(Vector3 from)
        {
            if (!Free) return;
            Vector3 d = Ground - new Vector3(from.x, 0f, from.z);
            if (d.sqrMagnitude < 0.01f) d = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f));
            d.y = 0f;
            _rb.linearVelocity = d.normalized * 3.5f + Vector3.up * 2.2f;
            Sfx.PlayVaried(SoundId.BallBounce, 0.45f);
        }

        /// <summary>Bé khều bóng bằng chân: bóng lăn theo hướng `dir` (`lift` = nảy lên bao nhiêu, khều nhẹ thì gần như lăn sát đất).</summary>
        public void Nudge(Vector3 dir, float speed, float lift = 1f)
        {
            if (!Free) return;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            _rb.linearVelocity = dir.normalized * speed + Vector3.up * lift;
            _rb.angularVelocity = new Vector3(dir.z, 0f, -dir.x).normalized * speed / Radius;   // lăn thật, không trượt
            Sfx.PlayVaried(SoundId.BallBounce, 0.2f + 0.08f * speed);
        }

        /// <summary>Bé ngậm bóng: bóng bám theo miệng bé.</summary>
        public void CarryWith(Func<Vector3> mouth)
        {
            _held = false;
            _carry = mouth;
            SetKinematic(true);
        }

        /// <summary>Bé nhả bóng xuống trước mặt.</summary>
        public void Drop(Vector3 forward) => Drop(forward, 1.2f, 1.5f);

        /// <summary>Nhả bóng: văng tới trước `push` m/giây, nảy lên `up` (nhả nhẹ ở chỗ phẳng thì bóng nằm yên tại chỗ).</summary>
        public void Drop(Vector3 forward, float push, float up)
        {
            if (_carry == null) return;
            _carry = null;
            SetKinematic(false);
            forward.y = 0f;
            _rb.linearVelocity = forward * push + Vector3.up * up;
        }

        private void LateUpdate()
        {
            if (_carry != null) transform.position = _carry();
        }

        private void Update()
        {
            _bounceCd -= Time.deltaTime;
            Vector3 p = transform.position;
            if (p.y < -3f || Mathf.Abs(p.x) > 14f || p.z < -17f || p.z > 18f) Respawn();   // bay ra ngoài vườn: về chỗ cũ
        }

        private bool _wet;

        /// <summary>
        /// Phase 21: rơi xuống hồ thì bóng nổi (lực đẩy nước), chậm lại, tõm nước 1 tiếng, rồi trôi dần vào bãi tắm cho bé ra nhặt.
        /// </summary>
        private void FixedUpdate()
        {
            if (_rb == null || _rb.isKinematic || GardenGround.Terrain == null) return;
            Vector3 p = transform.position;
            float level = GardenGround.WaterLevel;
            bool inPond = GardenGround.InPond(p);
            float sub = inPond ? Mathf.Clamp01((level + Radius * 0.3f - p.y) / Radius) : 0f;
            if (sub <= 0f)
            {
                _wet = false;
                return;
            }
            if (!_wet)
            {
                _wet = true;
                Sfx.Play(SoundId.SplashSmall, 0.5f, 0.85f);
            }
            _rb.AddForce(Vector3.up * (9.81f * 2.3f * sub), ForceMode.Acceleration);
            _rb.linearVelocity *= 1f - 0.05f * sub;
            NVec2 beach = GardenGround.Terrain.Pond.BeachPoint(-0.25f);
            var to = new Vector3(beach.X - p.x, 0f, beach.Y - p.z);
            if (to.sqrMagnitude > 0.04f) _rb.AddForce(to.normalized * (0.9f * sub), ForceMode.Acceleration);
        }

        private void Respawn()
        {
            _held = false;
            _carry = null;
            SetKinematic(false);
            _rb.linearVelocity = Vector3.zero;
            Vector3 p = _home + Vector3.up * 1.2f;
            _rb.position = p;   // dời thẳng (không nội suy vệt bay ngang vườn)
            transform.position = p;
        }

        /// <summary>Cầm / ngậm: tắt vật lý (bóng theo tay / miệng). Tắt luôn nội suy để vị trí đặt tay không bị kéo lại.</summary>
        private void SetKinematic(bool on)
        {
            _rb.isKinematic = on;
            _rb.interpolation = on ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
        }

        private void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < 1.2f || _bounceCd > 0f) return;
            _bounceCd = 0.08f;
            Sfx.Play(SoundId.BallBounce, Mathf.Clamp01(v / 9f) * 0.6f, UnityEngine.Random.Range(0.9f, 1.15f));
        }
    }

    /// <summary>
    /// Cần lông vũ (Phase 8.3): chậu nhỏ cắm cần, đầu cần là chùm lông vũ 3 màu. Kéo từ cần: chùm lông bay theo ngón tay,
    /// lắc lư; bé đuổi theo vồ. Thả tay: chùm lông bay về đầu cần.
    /// </summary>
    public sealed class FeatherWandView : MonoBehaviour
    {
        private Transform _lure;
        private Vector3 _lureRest = new Vector3(0.09f, 0.93f, 0f);   // chỗ chùm lông nằm yên (so với gốc cần)
        private Quaternion _lureRot = Quaternion.identity;
        private bool _held;
        private Vector3 _target;
        private float _wiggle;

        public bool Held => _held;
        public Vector3 LureGround => new Vector3(_lure.position.x, 0f, _lure.position.z);

        public static FeatherWandView Create(Transform parent, Vector3 home)
        {
            var go = new GameObject("FeatherWand");
            go.transform.SetParent(parent, false);
            go.transform.position = home;
            var v = go.AddComponent<FeatherWandView>();
            PropMount m = PropModels.Mount("Toy_FeatherWand", go.transform);
            if (m != null)   // model ngoài: phần "Lure" (chùm lông) bay theo ngón tay
            {
                v._lure = m.Part("Lure");
                if (v._lure != null)
                {
                    v._lureRest = v._lure.position - go.transform.position;
                    v._lureRot = v._lure.localRotation;
                }
                else v._lureRest = new Vector3(m.Max.x * 0.5f, m.Height, 0f);
            }
            if (v._lure == null) v.BuildCode(go.transform, m != null);
            var col = go.AddComponent<BoxCollider>();   // chạm trúng cả chậu + cần (to hơn hình cho dễ chạm)
            col.center = new Vector3(0f, 0.5f, 0f);
            col.size = new Vector3(0.7f, 1.1f, 0.7f);
            go.AddComponent<ToyHandle>().Kind = ToyKind.Feather;
            ToyHandle.Block(go, new Vector3(0f, 0.15f, 0f), new Vector3(0.36f, 0.3f, 0.36f));
            v._target = v._lure.position;
            return v;
        }

        /// <summary>Chậu + cần + chùm lông bằng khối (không có model, hoặc model chưa tách phần "Lure": chỉ dựng chùm lông).</summary>
        private void BuildCode(Transform root, bool lureOnly)
        {
            if (lureOnly)
            {
                _lure = Prim.Group(root, "Lure", _lureRest);
                BuildLure();
                return;
            }
            var go = root.gameObject;
            var v = this;
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.32f, 0.12f, 0.32f), Prim.Hex("#C77D4A"), smoothness: 0.2f);
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.245f, 0f), new Vector3(0.28f, 0.01f, 0.28f), Prim.Hex("#7A5236"));
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0.04f, 0.55f, 0f), new Vector3(0.03f, 0.36f, 0.03f), Prim.Hex("#B9865A"),
                      rotation: Quaternion.Euler(0f, 0f, -8f));
            v._lure = Prim.Group(go.transform, "Lure", new Vector3(0.09f, 0.93f, 0f));
            BuildLure();
        }

        private void BuildLure()
        {
            string[] colors = { "#F25C9B", "#6EC6FF", "#FFD23F" };
            for (int i = 0; i < 3; i++)
                Prim.Make(PrimitiveType.Sphere, _lure, new Vector3((i - 1) * 0.05f, 0.04f * (i % 2), 0f), new Vector3(0.07f, 0.2f, 0.03f), Prim.Hex(colors[i]),
                          smoothness: 0.3f, rotation: Quaternion.Euler(0f, 0f, (i - 1) * 25f));
        }

        public void Grab() => _held = true;

        public void Hold(Vector3 ground)
        {
            if (_held) _target = ground + Vector3.up * 0.35f;
        }

        public void Release() => _held = false;

        /// <summary>Bé vồ: chùm lông "giật" né sang bên 1 chút.</summary>
        public void Dodge()
        {
            _lure.position += new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), 0.25f, UnityEngine.Random.Range(-0.35f, 0.35f));
            Sfx.PlayVaried(SoundId.Swish, 0.3f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _wiggle += dt;
            Vector3 goal = _held ? _target + Vector3.up * Mathf.Sin(_wiggle * 6f) * 0.08f : transform.position + _lureRest;
            _lure.position = Vector3.Lerp(_lure.position, goal, 1f - Mathf.Exp(-dt * (_held ? 10f : 6f)));
            float k = _held ? 1f : 0.25f;
            _lure.localRotation = _lureRot * Quaternion.Euler(Mathf.Sin(_wiggle * 9f) * 25f * k, _wiggle * 140f * k, Mathf.Sin(_wiggle * 7f) * 18f * k);
        }
    }

    /// <summary>Máy thổi bong bóng: thùng gỗ sơn bạc hà đai đồng, loa kèn đồng, tay quay (model Toy_BubbleMachine 24/12, garden_build.py). Chạm = quay tay thổi 1 loạt
    /// bong bóng nối nhau bay ra từ miệng loa (chờ 4 giây).</summary>
    public sealed class BubbleMachineView : MonoBehaviour
    {
        private Transform _crank;
        private Vector3 _crankAxis = Vector3.right;   // trục quay tay quay, trong khung của phần
        private float _spin, _cooldown;

        public bool Ready => _cooldown <= 0f;

        /// <summary>Miệng loa kèn (khớp model) và hướng loa thổi ra: chếch lên, về phía camera.</summary>
        public Vector3 Nozzle => transform.position + new Vector3(0f, 0.84f, -0.2f);
        public static readonly Vector3 Blow = new Vector3(0f, 0.55f, -0.83f);

        public static BubbleMachineView Create(Transform parent, Vector3 home)
        {
            var go = new GameObject("BubbleMachine");
            go.transform.SetParent(parent, false);
            go.transform.position = home;
            var v = go.AddComponent<BubbleMachineView>();
            if (PropModels.Mount("Toy_BubbleMachine", go.transform) is PropMount m)   // model ngoài: phần "Crank" (gốc ở trục) quay khi thổi
            {
                v._crank = m.Part("Crank") ?? Prim.Group(go.transform, "Crank");
                v._crankAxis = v._crank.InverseTransformDirection(go.transform.right).normalized;
            }
            else v.BuildCode(go.transform);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.8f, 0.95f, 0.7f);
            go.AddComponent<ToyHandle>().Kind = ToyKind.Bubbles;
            ToyHandle.Block(go, new Vector3(0f, 0.4f, 0f), new Vector3(0.6f, 0.8f, 0.5f));
            return v;
        }

        private void BuildCode(Transform root)
        {
            var go = root.gameObject;
            var v = this;
            Color mint = Prim.Hex("#7FD6C2"), pink = Prim.Hex("#FF9EC4");
            foreach (float x in new[] { -0.2f, 0.2f })
                foreach (float z in new[] { -0.15f, 0.15f })
                    Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(x, 0.08f, z), new Vector3(0.06f, 0.08f, 0.06f), Prim.Hex("#9AA0A6"));
            Prim.Make(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.38f, 0f), new Vector3(0.55f, 0.45f, 0.45f), mint, smoothness: 0.4f);
            Prim.Make(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.45f, 0.22f, 0.38f), mint, smoothness: 0.4f);
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.78f, -0.1f), new Vector3(0.12f, 0.08f, 0.12f), pink, smoothness: 0.5f);
            Prim.Make(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.86f, -0.1f), new Vector3(0.18f, 0.012f, 0.18f), pink, smoothness: 0.5f);
            v._crank = Prim.Group(go.transform, "Crank", new Vector3(0.3f, 0.4f, 0f));
            Prim.Make(PrimitiveType.Cube, v._crank, new Vector3(0.03f, 0.08f, 0f), new Vector3(0.04f, 0.18f, 0.04f), Prim.Hex("#F2C84B"));
            Prim.Make(PrimitiveType.Sphere, v._crank, new Vector3(0.05f, 0.17f, 0f), Vector3.one * 0.07f, Prim.Hex("#E2463F"));
        }

        public void Puff()
        {
            _cooldown = 4f;
            _spin = 1.5f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _cooldown -= dt;
            if (_spin <= 0f) return;
            _spin -= dt;
            _crank.localRotation *= Quaternion.AngleAxis(560f * Mathf.Clamp01(_spin * 2.5f) * dt, _crankAxis);   // chậm dần rồi dừng
        }
    }

    /// <summary>1 bong bóng xà phòng (24/12: vỏ trong loang màu cầu vồng, shader PawAI/Bubble): phồng dần ở miệng loa rồi bay ra, vọt lên, lững lờ chìm dần,
    /// trôi lắc lư, phồng xẹp; chạm hoặc bé đớp thì vỡ "póc" thành vòng nước nhỏ. Tự vỡ sau 8 giây.</summary>
    public sealed class BubbleView : MonoBehaviour
    {
        private const float GrowSeconds = 0.4f;

        private static readonly int SeedId = Shader.PropertyToID("_Seed");
        private static Material _film;
        private static GlowFx _fx;

        private Vector3 _vel;
        private float _age, _size, _seed, _wait, _popT = -1f;
        private Material _mat;
        private SphereCollider _col;

        public bool Popped => _popT >= 0f;
        public float Height => transform.position.y;
        public Vector3 Ground => new Vector3(transform.position.x, 0f, transform.position.z);

        /// <summary>`delay` = chờ bấy nhiêu giây mới phồng ra ở miệng loa (từng quả nối nhau).</summary>
        public static BubbleView Create(Transform parent, Vector3 at, Vector3 velocity, float size, float seed, float delay = 0f)
        {
            var go = new GameObject("Bubble");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var v = go.AddComponent<BubbleView>();
            v._vel = velocity;
            v._size = size;
            v._seed = seed;
            v._wait = delay;
            GameObject ball = Prim.Make(PrimitiveType.Sphere, go.transform, Vector3.zero, Vector3.one * size, Prim.Hex("#BFEFFF"), smoothness: 0.95f);
            if (Film() is Material film)
            {
                v._mat = new Material(film);
                v._mat.SetFloat(SeedId, seed);
                var r = ball.GetComponent<Renderer>();
                r.sharedMaterial = v._mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            else Prim.Make(PrimitiveType.Sphere, go.transform, new Vector3(0.22f, 0.22f, -0.3f) * size, Vector3.one * size * 0.22f, Color.white, smoothness: 1f);
            v._col = go.AddComponent<SphereCollider>();
            v._col.radius = size * 0.8f;   // to hơn hình cho dễ chạm
            v._col.isTrigger = true;       // bóng ném bay xuyên qua, chỉ để chạm
            v._col.enabled = delay <= 0f;
            ToyHandle h = go.AddComponent<ToyHandle>();
            h.Kind = ToyKind.Bubbles;
            h.Bubble = v;
            go.transform.localScale = Vector3.zero;
            return v;
        }

        /// <summary>Vỏ bong bóng trong suốt; null = máy không chạy được shader (dùng quả cầu xanh nhạt như trước).</summary>
        private static Material Film()
        {
            if (_film != null) return _film;
            Shader sh = Shader.Find("PawAI/Bubble");
            if (sh != null && sh.isSupported) _film = new Material(sh) { name = "Bubble" };
            return _film;
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }

        public void Pop()
        {
            if (Popped) return;
            _popT = 0f;
            if (_col != null) _col.enabled = false;
            if (_wait > 0f) return;   // chưa kịp ra khỏi loa
            Sfx.Play(SoundId.Bubble, 0.6f, UnityEngine.Random.Range(0.85f, 1.25f));
            if (_fx == null) _fx = GlowFx.Create(transform.parent, 80);
            Vector3 c = transform.position;
            var film = new Color(0.8f, 0.95f, 1f);
            _fx.Emit(new Glow { Pos = c, Color = film, EndColor = new Color(0.75f, 0.7f, 1f), Size = _size * 0.95f, EndSize = _size * 1.7f, Life = 0.2f, Shape = GlowShape.Ring, Opacity = 0.15f });
            for (int i = 0; i < 9; i++)   // giọt xà phòng li ti văng ra rồi rơi
            {
                Vector3 d = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)).normalized;
                _fx.Emit(new Glow
                {
                    Pos = c + d * _size * 0.5f, Vel = d * UnityEngine.Random.Range(0.3f, 0.9f), Color = film, EndColor = film, Size = UnityEngine.Random.Range(0.016f, 0.032f), EndSize = 0.008f,
                    Life = UnityEngine.Random.Range(0.25f, 0.45f), Gravity = 3.5f, Drag = 1.5f, Shape = GlowShape.Dot, Opacity = 0.5f,
                });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_popT >= 0f)   // vỡ: màng co biến mất ngay, còn vòng nước
            {
                Destroy(gameObject);
                return;
            }
            if (_wait > 0f)
            {
                _wait -= dt;
                if (_wait > 0f) return;
                if (_col != null) _col.enabled = true;
            }
            _age += dt;
            float grow = Mathf.Clamp01(_age / GrowSeconds);
            grow = 1f - (1f - grow) * (1f - grow);
            _vel.y = Mathf.MoveTowards(_vel.y, -0.25f, dt * 0.6f);   // vọt lên rồi chìm dần
            _vel.x *= 1f - dt * 0.3f;
            _vel.z *= 1f - dt * 0.3f;
            Vector3 drift = new Vector3(Mathf.Sin(_age * 1.3f + _seed) * 0.25f, 0f, Mathf.Cos(_age * 1.1f + _seed) * 0.15f) * grow;
            Vector3 p = transform.position + (_vel * Mathf.Lerp(0.35f, 1f, grow) + drift) * dt;
            p.y = Mathf.Max(Mathf.Max(GardenGround.Height(p), GardenGround.WaterLevel) + 0.3f, p.y);   // Phase 21: không chìm xuống đất / nước
            transform.position = p;
            float wob = 1f + Mathf.Sin(_age * 5f + _seed) * (0.045f + 0.12f * Mathf.Exp(-_age * 2f));   // vừa rời loa rung nhiều, rồi êm dần
            transform.localScale = new Vector3(wob, 2f - wob, wob) * Mathf.Lerp(0.15f, 1f, grow);
            if (_age > 8f) Pop();
        }
    }

    /// <summary>
    /// Sân chơi trong vườn (Phase 8.3): bày đồ chơi đã mua, nhận chạm / kéo từ router, cho bé chơi (PetController.PlayTo),
    /// thấy bé nhặt được bóng / vồ trúng lông vũ / đớp trúng bong bóng thì gọi PlayService (vui + điểm Tốc độ) + tim + tiếng.
    /// Ưu tiên: đang nhặt bóng > đuổi lông vũ > đớp bong bóng > tự đẩy bóng chơi. Không có luật game ở đây.
    /// </summary>
    public sealed class ToyPlayground : MonoBehaviour
    {
        public static readonly NVec2 BallHome = GardenSpots.Toy(ToyKind.Ball);
        public static readonly NVec2 FeatherHome = GardenSpots.Toy(ToyKind.Feather);
        public static readonly NVec2 BubbleHome = GardenSpots.Toy(ToyKind.Bubbles);

        private enum Fetch { None, Chasing, Dribbling, Swimming }

        private PlayService _play;
        private Func<PetController> _pet;
        private BallView _ball;
        private FeatherWandView _feather;
        private BubbleMachineView _machine;
        private readonly List<BubbleView> _bubbles = new List<BubbleView>();
        /// <summary>Ném gần quá (bé chạy chưa tới 2 m) thì vẫn khều về nhưng không tính 1 lượt chơi (chống ném lấy lệ cho nhanh vui).</summary>
        private const float MinFetchMeters = 2f;

        private Fetch _fetch;
        private Vector3 _returnPoint;
        private float _fetchLeft, _pounceCd, _nudgeCd, _refusalCd, _selfPlayLeft, _fetchMeters;
        private int _nudges, _pats;
        private float _batLift = 0.06f, _helpCd;
        private bool _bubbleChase, _selfPlaying, _stalked;
        /// <summary>Nhịp khều bóng (Phase 24): bé giơ chân trước → `_batT` giây sau chân chạm bóng → bóng lăn; `_holdT` = bé đứng yên diễn.</summary>
        private float _batT = -1f, _batSpeed, _holdT;
        private Vector3 _batDir, _playGoal;
        private float _rollLookCd;
        private PetController _ignoredPet;

        public bool Paused { get; set; }

        /// <summary>Vị trí bóng đang nằm yên (cho bé tự tới chơi), null nếu không có bóng / bóng đang bay / đang bị cầm.</summary>
        /// 13/12: bóng còn lăn chậm cũng tính (bé tới vờn luôn, không đợi bóng dừng hẳn).
        public NVec2? BallRest => _ball != null && _ball.Free && !_ball.Floating && _ball.Speed < RollSlow ? new NVec2(_ball.Ground.x, _ball.Ground.z) : (NVec2?)null;

        /// <summary>Bóng lăn chậm hơn mức này (m/s) thì bé vờn được ngay (khều / vồ vào chỗ bóng sắp lăn tới).</summary>
        private const float RollSlow = 1.7f;

        public void Init(PlayService play, Func<PetController> pet, CosmeticsData owned)
        {
            _play = play;
            _pet = pet;
            if (owned != null)
                foreach (ToyKind k in owned.Toys) Build(k);
        }

        /// <summary>Bày 1 đồ chơi (chưa có thì dựng). Trả chỗ đặt (camera lia tới khi vừa mua).</summary>
        public Transform Build(ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Ball:
                    if (_ball == null) _ball = BallView.Create(transform, BallHome.ToGarden());
                    return _ball.transform;
                case ToyKind.Feather:
                    if (_feather == null) _feather = FeatherWandView.Create(transform, FeatherHome.ToGarden());
                    return _feather.transform;
                case ToyKind.Bubbles:
                    if (_machine == null) _machine = BubbleMachineView.Create(transform, BubbleHome.ToGarden());
                    return _machine.transform;
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ chạm / kéo (router gọi)

        public void BallGrab()
        {
            if (_ball == null) return;
            CancelFetch();
            _ball.Grab();
        }

        public void BallHold(Vector3 ground) => _ball?.Hold(ground);

        /// <summary>Thả bóng: bóng bay đi, bé chạy theo rồi lấy chân khều bóng lăn về chỗ bạn ném (không ngậm bóng).</summary>
        public void BallThrow()
        {
            if (_ball == null || !_ball.Held) return;
            _returnPoint = _ball.Ground;
            _ball.Throw();
            StartFetch();
        }

        public bool HasBall => _ball != null;

        public void BallTap()
        {
            if (_ball == null || !_ball.Free) return;   // bé đang ngậm / bạn đang cầm thì thôi
            PetController p = _pet();
            _returnPoint = p != null ? new Vector3(p.transform.position.x, 0f, p.transform.position.z) : _ball.Ground;
            if (!_ball.Floating) _ball.Kick(p != null ? p.transform.position : _ball.transform.position + Vector3.back);   // bóng nổi trên hồ: chạm là gọi bé ra vớt
            StartFetch();
        }

        public void FeatherGrab(Vector3 ground)
        {
            if (_feather == null) return;
            CancelFetch();
            _feather.Grab();
            _feather.Hold(ground);
            CanPlay(true);
        }

        public void FeatherHold(Vector3 ground) => _feather?.Hold(ground);

        public void FeatherRelease()
        {
            if (_feather == null || !_feather.Held) return;
            _feather.Release();
            PetController p = _pet();
            if (p != null && p.IsPlaying && !p.SelfPlaying) p.StopPlay();
        }

        /// <summary>Chạm máy bong bóng: thổi 8 bong bóng, bé nhảy đớp.</summary>
        public void MachineTap()
        {
            if (_machine == null || !_machine.Ready) return;
            _machine.Puff();
            Sfx.Play(SoundId.Bubble, 0.5f, 0.8f);
            for (int i = 0; i < 8; i++)
            {
                Vector3 vel = BubbleMachineView.Blow * UnityEngine.Random.Range(0.55f, 0.95f) + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0f, 0.25f), UnityEngine.Random.Range(-0.15f, 0.25f));
                _bubbles.Add(BubbleView.Create(transform, _machine.Nozzle, vel, i % 3 == 2 ? UnityEngine.Random.Range(0.11f, 0.16f) : UnityEngine.Random.Range(0.19f, 0.32f), i * 1.7f, i * 0.16f));
            }
            _bubbleChase = CanPlay(true);
        }

        public void BubbleTap(BubbleView b)
        {
            if (b != null && !b.Popped) b.Pop();
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            float dt = Time.deltaTime;
            _refusalCd -= dt;
            _pounceCd -= dt;
            _nudgeCd -= dt;
            _holdT -= dt;
            _helpCd -= dt;
            if (_batT >= 0f)
            {
                _batT -= dt;
                if (_batT < 0f && _ball != null) _ball.Nudge(_batDir, _batSpeed, _batLift);   // chân chạm bóng: lăn sát cỏ
            }
            _bubbles.RemoveAll(b => b == null || b.Popped);
            PetController pet = _pet();
            if (Paused || pet == null) return;
            IgnoreBallHits(pet);
            Vector3 pp = pet.transform.position;
            pp.y = 0f;
            bool selfPlay = _ball != null && pet.IsPlaying && pet.SelfPlaying && pet.PlayOwner == null;   // không phải đang đuổi bướm
            if (selfPlay && !_selfPlaying)   // bé vừa tự tới chơi bóng
            {
                _selfPlayLeft = 14f;
                _nudges = 0;
                _stalked = false;
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);   // hướng bé định khều bóng lăn tới
                _playGoal = _ball.Ground + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f;
            }
            _selfPlaying = selfPlay;
            _rollLookCd -= dt;
            if (_fetch != Fetch.None && _ball != null) UpdateFetch(pet, pp, dt);
            else if (_feather != null && _feather.Held) UpdateLure(pet, pp);
            else if (_bubbleChase) UpdateBubbles(pet, pp);
            else if (selfPlay) UpdateSelfPlay(pet, pp, dt);
            else if (RollingNear(pet, pp)) pet.PlayTo(_ball.GroundAhead(0.6f), true);   // bóng lăn ngang qua: bé thích thì lao theo vờn luôn
        }

        /// <summary>
        /// Thân bé (collider to để dễ chạm) không đụng vật lý với bóng: không thì bé chạy tới là đẩy bóng văng đi, chẳng bao giờ ngậm được,
        /// và lúc nhả bóng (bóng đang nằm trong collider của bé) bóng bị bắn ra. Bé tự hất bóng bằng Nudge.
        /// </summary>
        private void IgnoreBallHits(PetController pet)
        {
            if (_ball == null || pet == _ignoredPet) return;
            _ignoredPet = pet;
            foreach (Collider c in pet.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(_ball.Body, c, true);
        }

        private void StartFetch()
        {
            PetController pet = _pet();
            if (_ball == null || pet == null || !CanPlay(true)) return;
            _fetch = Fetch.Chasing;
            _fetchLeft = 15f;
            pet.PlayTo(_ball.Ground);
        }

        private void UpdateFetch(PetController pet, Vector3 pp, float dt)
        {
            _fetchLeft -= dt;
            if (_fetch == Fetch.Swimming)   // bé đang bơi ra vớt bóng: PondBathView cầm thân, xong thì gọi OnSwimDone
            {
                if (_fetchLeft <= 0f || !pet.IsPlaying) CancelFetch();
                else if (GardenGround.Terrain != null) pet.PlayTo(PondFetchRules.Entry(GardenGround.Terrain.Pond).ToGarden());
                return;
            }
            if (_fetchLeft <= 0f || !pet.IsPlaying || !_play.CanPlay() || _ball.Held)   // hết giờ / bạn bảo bé làm việc khác / bé mệt / bạn cầm bóng
            {
                bool stuck = _fetchLeft <= 0f && _ball.Floating;
                CancelFetch();
                if (stuck) AskHelp(pet);
                return;
            }
            Vector3 b = _ball.Ground;
            if (_ball.Floating && GardenGround.Terrain != null && PondFetchRules.NeedsSwim(GardenGround.Terrain, b.ToGround()) && _ball.Speed < 2f)
            {
                SwimFor(pet, pp);   // bóng rơi xuống hồ: bé ra bãi cát rồi bơi ra vớt
                return;
            }
            if (_fetch == Fetch.Chasing)
            {
                Vector3 bp = _ball.transform.position;
                bool grounded = bp.y - Mathf.Max(GardenGround.Height(bp), GardenGround.WaterLevel) < 0.6f;
                if (Vector3.Distance(pp, b) > 1.2f || _ball.Speed > 2.5f || !grounded)
                {
                    pet.PlayTo(grounded ? _ball.GroundAhead(0.5f) : b);   // đón đầu chỗ bóng đang lăn tới
                    return;
                }
                _fetch = Fetch.Dribbling;   // tới bóng: lấy chân khều từng nhịp lăn về chỗ bạn
                _fetchMeters = Vector3.Distance(b, _returnPoint);
                _fetchLeft = Mathf.Max(_fetchLeft, 20f);
                PetVoicePlayer.Play(VoiceMood.Happy, 0.35f);
            }
            if (Vector3.Distance(b, _returnPoint) < 1f && _ball.Speed < 1f && _batT < 0f)
            {
                _fetch = Fetch.None;
                if (_fetchMeters >= MinFetchMeters && _play.Reward(PlayKind.Fetch)) pet.Cheer(2);
                else PetVoicePlayer.Play(VoiceMood.Happy, 0.3f);
                pet.StopPlay();
                return;
            }
            float left = Vector3.Distance(b, _returnPoint);
            Dribble(pet, pp, _returnPoint, Mathf.Clamp(left * 0.7f, 1.2f, 2.3f), false, false);
        }

        /// <summary>
        /// Vờn bóng bằng chân: bé vòng ra sau quả bóng (phía ngược `goal`), đứng lại giơ chân trước khều 1 cái cho bóng lăn về `goal`,
        /// rồi chạy theo khều tiếp. `stalk` = lần đầu khom người lắc mông rình rồi mới vồ (lúc tự chơi). true = vừa khều.
        /// </summary>
        private bool Dribble(PetController pet, Vector3 pp, Vector3 goal, float speed, bool selfPlay, bool stalk)
        {
            if (_holdT > 0f || _batT >= 0f)   // đang rình / đang giơ chân: đứng yên tại chỗ
            {
                pet.PlayTo(pp, selfPlay);
                return false;
            }
            float speedNow = _ball.Speed;
            bool rolling = speedNow > 0.3f;
            // 13/12: bóng còn lăn thì nhắm vào chỗ bóng sắp tới (lúc chân chạm bóng), không đợi bóng dừng hẳn
            Vector3 b = rolling ? _ball.GroundAhead(PetEmotes.Seconds(PetEmote.PawBat) * PetEmotes.PawBatContact + 0.2f) : _ball.Ground;
            Vector3 dir = goal - b;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = pet.transform.forward;
            dir.y = 0f;
            dir = dir.normalized;
            Vector3 toBall = b - pp;
            float d = toBall.magnitude;
            float lined = d > 0.05f ? Vector3.Dot(toBall / d, dir) : 0f;
            // bóng lăn chậm tới gần chân: vờn luôn (khều từ phía đang đứng, hướng khều lái dần về `goal`), không cần vòng ra sau bóng
            bool batRolling = rolling && speedNow < RollSlow && d < 0.6f && _nudgeCd <= 0f;
            if (batRolling)
            {
                Vector3 from = d > 0.05f ? toBall / d : dir;
                dir = (from + dir).sqrMagnitude > 0.01f ? (from + dir).normalized : dir;
                lined = 1f;
            }
            if (!batRolling && (d > 0.8f || lined < 0.45f || speedNow > 1.2f || _nudgeCd > 0f))
            {
                bool creep = d < 1.3f && speedNow < 1.2f;   // ở gần: rón rén bước tới (không lao ào vào bóng)
                Vector3 target = b - dir * 0.34f;   // ngay sau quả bóng (giữ khoảng hở 0,26 m tới mặt bóng như trước, bóng nay bán kính 0,08 m)
                if (lined < 0.2f && d < 1.4f)   // bé đang đứng phía trước bóng: vòng qua 1 bên, không giẫm xuyên bóng
                {
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    target = b + side * (Vector3.Dot(-toBall, side) >= 0f ? 0.6f : -0.6f) - dir * 0.15f;
                }
                pet.PlayTo(target, selfPlay, null, !creep);
                return false;
            }
            if (stalk && !_stalked && rolling) _stalked = true;   // bóng đang lăn: vồ luôn, không đứng rình (bóng lăn mất)
            if (stalk && !_stalked)   // rình trước khi vồ
            {
                _stalked = true;
                _pats = 0;   // rình xong là vồ luôn
                _holdT = PetEmotes.Seconds(PetEmote.ButtWiggle);
                pet.Stalk(b);
                pet.PlayTo(pp, selfPlay);
                return false;
            }
            pet.PawBat(b);
            pet.PlayTo(pp, selfPlay);
            float bat = PetEmotes.Seconds(PetEmote.PawBat);
            _batT = bat * PetEmotes.PawBatContact;   // lúc chân chạm bóng trong cử chỉ khều
            if (_pats > 0)   // vờn: vỗ nhẹ 1, 2 cái (đổi chân), bóng chỉ nhích chút xíu, rồi mới khều đi
            {
                _pats--;
                _holdT = bat * 0.85f;
                _batDir = Quaternion.Euler(0f, UnityEngine.Random.Range(-40f, 40f), 0f) * dir;
                _batSpeed = UnityEngine.Random.Range(0.18f, 0.32f);
                _batLift = 0.02f;
                _nudgeCd = 0f;
                return false;
            }
            _holdT = bat * 0.75f;
            _batDir = dir + Vector3.Cross(Vector3.up, dir) * UnityEngine.Random.Range(-0.12f, 0.12f);
            _batSpeed = speed;
            _batLift = 0.06f;
            _nudgeCd = 0.6f;
            _pats = UnityEngine.Random.value < 0.6f ? UnityEngine.Random.Range(1, 3) : 0;   // lần sau vờn trước 1, 2 cái
            return true;
        }

        /// <summary>Bóng nổi trên hồ: bé chạy ra bãi cát, tới nơi thì bơi ra vớt (không bơi được thì nhờ bạn kéo bóng lên giúp).</summary>
        private void SwimFor(PetController pet, Vector3 pp)
        {
            Vector3 entry = PondFetchRules.Entry(GardenGround.Terrain.Pond).ToGarden();
            _fetchLeft = Mathf.Max(_fetchLeft, 6f);
            if (Vector3.Distance(pp, new Vector3(entry.x, 0f, entry.z)) > 0.9f)
            {
                pet.PlayTo(entry);
                return;
            }
            if (pet.SwimFetch(_ball, OnSwimDone))
            {
                _fetch = Fetch.Swimming;
                _fetchLeft = PondFetchRules.GiveUpSeconds + 15f;
                return;
            }
            CancelFetch();
            AskHelp(pet);
        }

        /// <summary>Bé bơi xong: ngậm được bóng về nhả trên cỏ thì tính 1 lượt nhặt bóng.</summary>
        private void OnSwimDone(bool ok)
        {
            if (_fetch != Fetch.Swimming) return;
            _fetch = Fetch.None;
            PetController p = _pet();
            if (p == null) return;
            bool playing = p.IsPlaying && !p.SelfPlaying;
            if (ok)
            {
                if (_play.Reward(PlayKind.Fetch)) p.Cheer(2);
                else PetVoicePlayer.Play(VoiceMood.Happy, 0.3f);
            }
            else if (playing && _ball != null && _ball.Floating) AskHelp(p);
            if (playing) p.StopPlay();
        }

        /// <summary>Bé không vớt được bóng dưới hồ: nhờ bạn kéo bóng lên bờ (cách nhau ≥ 8 giây).</summary>
        private void AskHelp(PetController pet)
        {
            if (_helpCd > 0f) return;
            _helpCd = 8f;
            GardenUi.Toast("Bóng rơi xuống hồ, bé không lấy được. Bạn kéo bóng lên bờ giúp bé nhé!", 3f);
            pet?.Refuse();
        }

        private void CancelFetch()
        {
            if (_fetch == Fetch.None) return;
            if (_ball != null) _ball.Drop(Vector3.zero);
            _fetch = Fetch.None;
            PetController p = _pet();
            if (p != null && p.IsPlaying && !p.SelfPlaying) p.StopPlay();
        }

        private void UpdateLure(PetController pet, Vector3 pp)
        {
            if (!_play.CanPlay()) return;
            Vector3 lure = _feather.LureGround;
            pet.PlayTo(lure);
            if (Vector3.Distance(pp, lure) >= 0.8f || _pounceCd > 0f) return;
            _pounceCd = 1.3f;
            pet.Pounce();
            _feather.Dodge();
            if (_play.Reward(PlayKind.Pounce)) pet.Cheer(1);
        }

        /// <summary>Đuổi bong bóng: ưu tiên quả thấp (bé với tới) gần nhất; quả còn cao thì đứng chờ bên dưới. Vỡ hết thì thôi.</summary>
        private void UpdateBubbles(PetController pet, Vector3 pp)
        {
            if (_bubbles.Count == 0 || !_play.CanPlay())
            {
                _bubbleChase = false;
                if (pet.IsPlaying && !pet.SelfPlaying) pet.StopPlay();
                return;
            }
            BubbleView best = null;
            float bestScore = float.MaxValue, bd = 0f;
            foreach (BubbleView b in _bubbles)
            {
                float d = Vector3.Distance(pp, b.Ground);
                float score = d + (b.Height > 1.7f ? 6f : 0f);   // cao quá 1,7 m: bé chưa với tới
                if (score < bestScore)
                {
                    bestScore = score;
                    bd = d;
                    best = b;
                }
            }
            pet.PlayTo(best.Ground);
            if (best.Height > 1.7f || bd >= 0.7f || _pounceCd > 0f) return;
            _pounceCd = 0.6f;
            pet.Pounce();
            best.Pop();
            if (_play.Reward(PlayKind.BubblePop)) pet.Cheer(1);
        }

        /// <summary>
        /// Bé tự chơi (bộ não quyết lúc rảnh): rình lắc mông rồi vồ, lấy chân khều bóng lăn đi 3 nhịp rồi thôi
        /// (quá 14 giây chưa xong cũng thôi: bóng kẹt góc rào).
        /// </summary>
        private void UpdateSelfPlay(PetController pet, Vector3 pp, float dt)
        {
            _selfPlayLeft -= dt;
            if (_selfPlayLeft <= 0f || _ball.Floating)   // bóng lăn xuống hồ: thôi (bạn chạm bóng thì bé bơi ra vớt)
            {
                _nudges = 0;
                pet.StopPlay();
                return;
            }
            bool first = !_stalked;
            if (!Dribble(pet, pp, _playGoal, first ? 2.2f : UnityEngine.Random.Range(1.1f, 1.9f), true, true)) return;
            if (first) pet.Pounce();   // nhát đầu sau khi rình: vồ tới
            if (_play.Reward(PlayKind.SelfPlay)) pet.Cheer(1);
            if (++_nudges < 3)
            {
                Vector3 b = _ball.Ground;   // nhịp sau khều hơi lệch hướng như mèo vờn thật
                Vector3 dir = (_playGoal - b).normalized;
                float a = UnityEngine.Random.Range(-50f, 50f);
                _playGoal = b + Quaternion.Euler(0f, a, 0f) * dir * 3f;
                return;
            }
            _nudges = 0;
            pet.StopPlay();
        }

        /// <summary>
        /// 13/12: bóng đang lăn (chậm) gần bé đang rảnh thì như mèo thật, bé hay lao theo vờn luôn, không cần bạn ném hay đợi bóng dừng
        /// (hôm nay mong chơi bóng / khoái bóng nhất thì gần như lần nào cũng đuổi). Mỗi giây xét 1 lần.
        /// </summary>
        private bool RollingNear(PetController pet, Vector3 pp)
        {
            if (_ball == null || !_ball.Free || _ball.Floating || _rollLookCd > 0f || !pet.IsFree) return false;
            float sp = _ball.Speed;
            if (sp < 0.25f || sp > 3f || Vector3.Distance(pp, _ball.Ground) > 3.5f) return false;
            _rollLookCd = 1f;
            if (!_play.CanPlay()) return false;
            bool eager = _play.Eager != null && _play.Eager();
            return UnityEngine.Random.value < (eager ? 0.85f : 0.45f);
        }

        /// <summary>Bé chơi được không; không được thì (có `toast`) nhắc lý do + bé lắc đầu (cách nhau ≥ 4 giây).</summary>
        private bool CanPlay(bool toast)
        {
            if (_play.CanPlay(out string why)) return true;
            if (!toast || _refusalCd > 0f) return false;
            _refusalCd = 4f;
            GardenUi.Toast("Bé chưa chơi được: " + why);
            _pet()?.Refuse();
            return false;
        }
    }
}
