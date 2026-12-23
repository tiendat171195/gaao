using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Điểm đào kho báu hôm nay (Phase 7.3). Chạm vào = bé chạy tới đào. Có collider để chạm trúng nhưng không nằm trong nhóm vật cản.
    /// 17/12 (Dat: "làm đẹp hơn chỗ đào kho báu mỗi ngày, hiện hơi xấu và không thật"): bỏ ụ cầu + dấu X đỏ + bi vàng xoay;
    /// giờ là đất vừa xới thật (<see cref="DigSpotGen"/>) có góc rương gỗ cũ ló lên, thỉnh thoảng lóe sáng. Lúc đào (<see cref="Pop"/>):
    /// đất văng từng đợt + bụi, ụ xẹp thành hố, rương trồi lên, bật nắp lộ vàng, vài đồng xu nảy ra; rương lặn đi, hố còn lại 1 lúc rồi lấp dần.
    /// </summary>
    public sealed class TreasureSpotView : MonoBehaviour
    {
        private const float DigSeconds = 1.15f, RiseAt = 0.55f, RiseSeconds = 0.8f, OpenAt = 1.45f, OpenSeconds = 0.4f, SinkAt = 3.6f, HoleSeconds = 22f;

        private sealed class Bit
        {
            public Transform T;
            public Vector3 V, Spin;
            public float R, Settled = -1f;
            public bool Coin;
        }

        private Transform _mound, _hole, _chest, _lid, _loot;
        private GlowFx _fx;
        private Mesh _clodMesh, _coinMesh;
        private Material[] _clodMats, _coinMats;
        private readonly List<Bit> _bits = new List<Bit>();
        private Vector3 _restPos;
        private Quaternion _restRot, _upRot;
        private float _t, _glintIn = 1.2f, _digT = -1f, _spray;
        private int _seed, _cue;

        /// <summary>Chỉ số điểm đào trong danh sách hôm nay (DailyService.DigSpots).</summary>
        public int Index { get; private set; }

        /// <summary>Đang diễn cảnh đào (đất văng, rương trồi lên, mở nắp).</summary>
        public bool Digging => _digT >= 0f && _digT < SinkAt;

        /// <summary>Miệng rương (thế giới) — bé ngó vào lúc bật nắp.</summary>
        public Vector3 ChestTop => _chest != null ? _chest.TransformPoint(new Vector3(0f, DigSpotGen.ChestH, 0f)) : transform.position;

        public static TreasureSpotView Create(Transform parent, Vector3 at, int index)
        {
            var go = new GameObject("Treasure" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var v = go.AddComponent<TreasureSpotView>();
            v.Index = index;
            v._seed = Mathf.Abs(Mathf.RoundToInt(at.x * 73.1f) * 31 + Mathf.RoundToInt(at.z * 131.7f) * 17 + index * 7) % 9973 + 1;
            var col = go.AddComponent<SphereCollider>();   // chạm trúng (to hơn ụ đất cho dễ chạm)
            col.center = new Vector3(0f, 0.25f, 0f);
            col.radius = 0.65f;
            v.Build(at);
            return v;
        }

        private void Build(Vector3 at)
        {
            Func<float, float, float> ground = (x, z) => GardenGround.Height(at.x + x, at.z + z) - at.y;   // mảng đất bám theo dốc vườn
            GameObject mound = SceneryUnity.Spawn(DigSpotGen.Mound(_seed, ground), transform, "Mound");
            _mound = mound != null ? mound.transform : null;
            GameObject hole = SceneryUnity.Spawn(DigSpotGen.Hole(_seed, ground), transform, "Hole", ShadowCastingMode.Off);
            _hole = hole != null ? hole.transform : null;
            if (_hole != null) _hole.gameObject.SetActive(false);
            // rương vùi nghiêng: chỉ ló góc nắp phía trước-phải lên khỏi ụ đất
            float yaw = (_seed * 47) % 360;
            _chest = new GameObject("Chest").transform;
            _chest.SetParent(transform, false);
            _restRot = Quaternion.Euler(-15f, yaw, 15f);
            _upRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 c = _restRot * ToU(DigSpotGen.PeekCorner) + new Vector3(0.04f, 0f, 0f);   // góc nắp so với tâm (trước khi hạ xuống)
            float top = DigSpotGen.MoundTop(_seed, c.x, c.z) + ground(c.x, c.z);
            _restPos = new Vector3(0.04f, top + 0.05f - c.y, 0f);   // góc nắp ló 5 cm trên mặt ụ, phần còn lại vùi dưới đất
            _chest.localPosition = _restPos;
            _chest.localRotation = _restRot;
            Transform frame = Prim.Group(_chest, "Frame");
            frame.localRotation = Quaternion.Euler(0f, 180f, 0f);   // ô model đồ vật quay mặt trước về -Z, rương ở đây quay về +Z
            PropMount model = PropModels.Mount("Prop_TreasureChest", frame);
            if (model == null) SceneryUnity.Spawn(DigSpotGen.Chest(_seed), _chest, "Body");
            GameObject loot = SceneryUnity.Spawn(DigSpotGen.Loot(_seed), _chest, "Loot", ShadowCastingMode.Off);
            _loot = loot != null ? loot.transform : null;
            if (_loot != null) _loot.gameObject.SetActive(false);
            _lid = new GameObject("LidHinge").transform;
            _lid.SetParent(_chest, false);
            _lid.localPosition = new Vector3(0f, DigSpotGen.ChestH, -DigSpotGen.ChestD * 0.5f);
            if (model == null) SceneryUnity.Spawn(DigSpotGen.ChestLid(_seed), _lid, "Lid");
            else if (model.Part("Lid") is Transform lid) lid.SetParent(_lid, true);   // nắp của model xoay theo bản lề
            _fx = GlowFx.Create(transform, 160);
            _clodMesh = SceneryUnity.ToMesh(DigSpotGen.Clod(_seed, 0.032f), out _clodMats);
            _coinMesh = SceneryUnity.ToMesh(DigSpotGen.Coin(), out _coinMats);
        }

        /// <summary>Vừa đào xong: diễn cảnh đào rồi tự hủy (hố lấp dần sau ~22 giây).</summary>
        public void Pop()
        {
            if (_digT >= 0f) return;
            _digT = 0f;
            _cue = 0;
            Collider c = GetComponent<Collider>();
            if (c != null) c.enabled = false;
            if (_hole != null)
            {
                _hole.gameObject.SetActive(true);
                _hole.localScale = new Vector3(0.7f, 0.2f, 0.7f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _t += dt;
            UpdateBits(dt);
            if (_digT < 0f)
            {
                Glint(dt);
                return;
            }
            _digT += dt;
            float t = _digT;
            Cue(0f, () => Sfx.PlayVaried(SoundId.Dig, 0.55f, 0.06f));
            Cue(0.55f, () => Sfx.PlayVaried(SoundId.Dig, 0.45f, 0.08f));
            Cue(OpenAt, OpenChest);
            // 1) bới: đất văng từng đợt + bụi, ụ xẹp dần, hố loang ra
            if (t < DigSeconds)
            {
                _spray -= dt;
                if (_spray <= 0f)
                {
                    _spray = 0.11f;
                    for (int i = 0; i < 2; i++) Throw(false);
                    Dust();
                }
            }
            float dig = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / DigSeconds));
            if (_mound != null)
            {
                _mound.localScale = new Vector3(1f + 0.08f * dig, Mathf.Lerp(1f, 0.25f, dig), 1f + 0.08f * dig);
                if (t > DigSeconds + 0.1f && _mound.gameObject.activeSelf) _mound.gameObject.SetActive(false);
            }
            if (_hole != null)
            {
                float h = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.2f) / 0.9f));
                float fill = Mathf.Clamp01((t - HoleSeconds) / 1.2f);   // lấp dần
                _hole.localScale = new Vector3(Mathf.Lerp(0.7f, 1f, h), Mathf.Lerp(0.2f, 1f, h) * (1f - fill), Mathf.Lerp(0.7f, 1f, h));
            }
            // 2) rương trồi lên, nằm thẳng lại, nảy nhẹ
            if (_chest != null && t < SinkAt)
            {
                float u = Mathf.Clamp01((t - RiseAt) / RiseSeconds);
                float e = 1f - Mathf.Pow(1f - u, 3f);
                float bob = u > 0f && u < 1f ? Mathf.Sin(u * Mathf.PI) * 0.035f : 0f;
                _chest.localPosition = Vector3.Lerp(_restPos, new Vector3(0f, 0.01f, 0f), e) + Vector3.up * bob;
                _chest.localRotation = Quaternion.Slerp(_restRot, _upRot, e) * Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 3f) * 4f * (1f - u));
            }
            // 3) bật nắp
            if (_lid != null)
            {
                float o = Mathf.Clamp01((t - OpenAt) / OpenSeconds);
                float back = 1f - Mathf.Pow(1f - o, 2.2f);
                float shake = o < 1f ? 0f : Mathf.Sin((t - OpenAt - OpenSeconds) * 18f) * 3f * Mathf.Exp(-(t - OpenAt - OpenSeconds) * 6f);
                _lid.localRotation = Quaternion.Euler(-108f * back + shake, 0f, 0f);
                if (o > 0f && o < 1f && Random.value < dt * 30f) _fx.Twinkle(ChestTop + Random.insideUnitSphere * 0.12f, GlowFx.Hdr(Gold, 2.4f), 0.13f, 0.45f);
            }
            // 4) rương lặn xuống hố, xu nằm lại 1 lúc
            if (_chest != null && t >= SinkAt)
            {
                float k = Mathf.Clamp01((t - SinkAt) / 0.7f);
                _chest.localScale = Vector3.one * (1f - k * k);
                _chest.localPosition = new Vector3(0f, 0.01f - 0.12f * k, 0f);
                if (k >= 1f)
                {
                    Destroy(_chest.gameObject);
                    _chest = null;
                }
            }
            if (t > HoleSeconds + 1.3f) Destroy(gameObject);
        }

        private static readonly Color Gold = new Color(1f, 0.82f, 0.38f);

        private static Vector3 ToU(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>Chưa đào: góc nắp ló khỏi đất thỉnh thoảng lóe 1 cái (như kim loại bắt nắng), lâu lâu lóe đôi.</summary>
        private void Glint(float dt)
        {
            if (_chest == null || _fx == null) return;
            _glintIn -= dt;
            if (_glintIn > 0f) return;
            bool twice = Random.value < 0.3f;
            _glintIn = twice ? 0.22f : Random.Range(1.6f, 3.4f);
            Vector3 at = _chest.TransformPoint(ToU(DigSpotGen.PeekCorner)) + Vector3.up * 0.015f;
            _fx.Twinkle(at, GlowFx.Hdr(Gold, 2.6f), Random.Range(0.16f, 0.24f), 0.55f, 120f);
        }

        /// <summary>Mỗi mốc thời gian của cảnh đào chạy đúng 1 lần.</summary>
        private void Cue(float at, Action act)
        {
            int bit = at <= 0f ? 1 : at < 1f ? 2 : 4;
            if ((_cue & bit) != 0 || _digT < at) return;
            _cue |= bit;
            act();
        }

        private void OpenChest()
        {
            if (_chest == null) return;
            if (_loot != null) _loot.gameObject.SetActive(true);
            Vector3 top = ChestTop + Vector3.up * 0.06f;
            _fx.Flash(top, GlowFx.Hdr(Gold, 1.8f), 0.9f, 0.3f);
            _fx.Burst(top, GlowFx.Hdr(Gold, 2.2f), 22, 1.6f, 0.06f, 0.9f, GlowFx.Hdr(new Color(1f, 0.6f, 0.2f), 1.2f), gravity: -0.6f, drag: 2.2f, shape: GlowShape.Star);
            for (int i = 0; i < 5; i++) Throw(true);
            Sfx.Play(SoundId.Treasure, 0.5f);
            Sfx.PlayVaried(SoundId.CoinGain, 0.3f, 0.05f);
        }

        /// <summary>1 cục đất (hoặc 1 đồng xu) văng ra từ giữa điểm đào.</summary>
        private void Throw(bool coin)
        {
            Mesh mesh = coin ? _coinMesh : _clodMesh;
            if (mesh == null || _bits.Count > 40) return;
            var go = new GameObject(coin ? "Coin" : "Clod");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = coin ? _coinMats : _clodMats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Vector2 d = Random.insideUnitCircle.normalized;
            float s = coin ? 1f : Random.Range(0.55f, 1.35f);
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = coin ? ChestLocalTop() : new Vector3(d.x * 0.12f, 0.06f, d.y * 0.12f);
            go.transform.localRotation = Random.rotation;
            float out_ = coin ? Random.Range(0.35f, 0.8f) : Random.Range(0.9f, 2f);
            _bits.Add(new Bit
            {
                T = go.transform, Coin = coin, R = (coin ? 0.006f : 0.02f) * s,
                V = new Vector3(d.x * out_, coin ? Random.Range(2.2f, 3f) : Random.Range(1.4f, 2.6f), d.y * out_),
                Spin = Random.insideUnitSphere * (coin ? 900f : 520f),
            });
        }

        private Vector3 ChestLocalTop() => transform.InverseTransformPoint(ChestTop) + Vector3.up * 0.04f;

        /// <summary>Bụi đất bốc lên (đục, nâu nhạt) lúc bới.</summary>
        private void Dust()
        {
            if (_fx == null) return;
            Vector3 at = transform.position + new Vector3(Random.Range(-0.15f, 0.15f), 0.08f, Random.Range(-0.15f, 0.15f));
            _fx.Emit(new Glow
            {
                Pos = at, Vel = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.25f, 0.6f), Random.Range(-0.3f, 0.3f)),
                Color = new Color(0.55f, 0.43f, 0.32f, 0.55f), EndColor = new Color(0.62f, 0.52f, 0.42f, 0f),
                Size = 0.22f, EndSize = 0.55f, Life = 0.8f, Drag = 1.6f, Gravity = -0.1f, Shape = GlowShape.Smoke, Opacity = 0.6f,
                Angle = Random.Range(0f, 360f), Spin = Random.Range(-40f, 40f),
            });
        }

        /// <summary>Cục đất / xu bay theo trọng lực, nảy nhẹ khi chạm đất rồi nằm yên; nằm đủ lâu thì nhỏ dần biến mất.</summary>
        private void UpdateBits(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                Bit b = _bits[i];
                if (b.T == null)
                {
                    _bits.RemoveAt(i);
                    continue;
                }
                if (b.Settled < 0f)
                {
                    b.V.y -= 9.8f * dt;
                    Vector3 p = b.T.position + b.V * dt;
                    b.T.Rotate(b.Spin * dt, Space.World);
                    float floor = GardenGround.Height(p.x, p.z) + b.R;
                    if (p.y <= floor && b.V.y < 0f)
                    {
                        p.y = floor;
                        if (-b.V.y > 1.2f) b.V = new Vector3(b.V.x * 0.45f, -b.V.y * 0.3f, b.V.z * 0.45f);   // nảy nhẹ
                        else
                        {
                            b.Settled = 0f;
                            b.T.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
                        }
                    }
                    b.T.position = p;
                    continue;
                }
                b.Settled += dt;
                float life = b.Coin ? 2.6f : 6f;
                if (b.Settled < life) continue;
                float k = Mathf.Clamp01((b.Settled - life) / 0.6f);
                b.T.localScale *= 1f - Mathf.Min(1f, dt * 4f * k + 0.001f);
                if (k >= 1f || b.T.localScale.x < 0.02f)
                {
                    Destroy(b.T.gameObject);
                    _bits.RemoveAt(i);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>(true))   // lưới dựng riêng cho điểm này (ụ, hố, rương, vàng)
                if (mf.sharedMesh != null && mf.sharedMesh != _clodMesh && mf.sharedMesh != _coinMesh) Destroy(mf.sharedMesh);
            if (_clodMesh != null) Destroy(_clodMesh);
            if (_coinMesh != null) Destroy(_coinMesh);
        }
    }

    /// <summary>
    /// Cờ đỏ của hòm thư (Phase 7.3): dựng lên + dấu "!" nhấp nhô khi có quà / thưởng nhiệm vụ chờ nhận, hạ xuống khi đã nhận hết.
    /// Chỉ hỏi `raised` (DailyService.HasSomethingToClaim) mỗi nửa giây.
    /// </summary>
    public sealed class MailboxFlag : MonoBehaviour
    {
        private Transform _flag;
        private Transform _bang;
        private Func<bool> _raised;
        private float _angle, _check, _t;
        private bool _up;

        public void Init(Transform flagPivot, Func<bool> raised)
        {
            _flag = flagPivot;
            _raised = raised;
            _bang = MemorialView.Text3D(transform, new Vector3(0f, 1.95f, -0.1f), "!", 0.42f, Prim.Hex("#FFD23F"), FontStyle.Bold).transform;
            _up = _raised != null && _raised();
            _angle = _up ? 0f : 80f;
            Apply();
        }

        private void Update()
        {
            if (_flag == null) return;
            float dt = Time.deltaTime;
            _t += dt;
            if ((_check -= dt) <= 0f)
            {
                _check = 0.5f;
                _up = _raised != null && _raised();
            }
            _angle = Mathf.MoveTowards(_angle, _up ? 0f : 80f, dt * 260f);   // dựng / hạ cờ
            Apply();
        }

        private void Apply()
        {
            _flag.localRotation = Quaternion.Euler(_angle, 0f, 0f);
            if (_bang == null) return;
            _bang.gameObject.SetActive(_up);
            _bang.localPosition = new Vector3(0f, 1.95f + Mathf.Abs(Mathf.Sin(_t * 4f)) * 0.12f, -0.1f);
        }
    }
}
