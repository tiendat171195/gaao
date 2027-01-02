using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Các bạn tí hon (2/1, G110): nấp sau gốc cây, tảng đá, thò ra thụt vào lúc bé đi gần tới. Chạm trúng lúc đang thò ra thì nhảy ra chào, rồi lon ton nối đuôi theo bé
    /// tới hết chuyến. Không chạm thì thôi, chuyến khác lại nấp chỗ khác.
    /// </summary>
    public sealed class WalkPeekView : MonoBehaviour
    {
        private const float Seen = 17f, Step0 = 0.52f, Gap = 0.27f, Crumb = 0.1f, Scale = 1.05f, HideScale = 1.55f;   // nấp ở xa thì to hơn cho dễ thấy, ra đi cạnh bé thì nhỏ lại
        private const int MostFollow = 5;

        private sealed class Hidden
        {
            public WalkHider H;
            public Transform T;
            public float Out, Clock, Side, Glint;
            public bool Found, Gone;
        }

        private sealed class Friend
        {
            public int Kind;
            public Transform T;
            public Vector3 Pos, From;
            public float Jump, Hop, Pop = -1f, Bye = -1f;
        }

        private Transform _stage;
        private WalkMap _map;
        private Camera _cam;
        private GlowFx _fx;
        private readonly List<Hidden> _hidden = new List<Hidden>();
        private readonly List<Friend> _friends = new List<Friend>();
        private readonly List<Vector3> _trail = new List<Vector3>();   // vết chân bé, mới nhất trước

        /// <summary>1 bạn vừa thò đầu ra gần bé (thế giới): bé vểnh tai nhìn về phía đó.</summary>
        public Vector3? Glance { get; private set; }

        /// <summary>Bạn đang nấp gần nhất phía trước (trong cảnh): máy quay nghiêng về phía đó để lọt khung hình. null = không có ai.</summary>
        public Vector3? Near { get; private set; }

        /// <summary>Lần đầu trong chuyến có bạn thò đầu ra trong tầm mắt.</summary>
        public Action FirstPeek;

        /// <summary>Vừa tìm ra bạn kiểu này.</summary>
        public Action<int> Found;

        private int Staying
        {
            get
            {
                int n = 0;
                foreach (Friend f in _friends)
                    if (f.Bye < 0f) n++;
                return n;
            }
        }

        private bool _told;

        public static WalkPeekView Create(Transform stage, WalkMap map, Camera cam, GlowFx fx, IReadOnlyList<WalkHider> hiders)
        {
            var go = new GameObject("WalkPeeks");
            go.transform.SetParent(stage, false);
            var v = go.AddComponent<WalkPeekView>();
            v._stage = stage;
            v._map = map;
            v._cam = cam;
            v._fx = fx;
            foreach (WalkHider h in hiders) v._hidden.Add(new Hidden { H = h, Clock = Random.Range(0f, 2f) });
            return v;
        }

        private Transform Body(int kind)
        {
            GameObject go = SceneryUnity.Spawn(WalkWonderGen.Peek((WalkPeek)kind), transform, "Peek" + (WalkPeek)kind);
            return go.transform;
        }

        private static void Free(Transform t)
        {
            if (t == null) return;
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            Destroy(t.gameObject);
        }

        private void OnDestroy()
        {
            foreach (Hidden h in _hidden) Free(h.T);
            foreach (Friend f in _friends) Free(f.T);
        }

        /// <summary>Thêm 1 bạn đã đi theo sẵn (ảnh xem trước).</summary>
        private void Join(int kind, Vector3 at) => _friends.Add(new Friend { Kind = kind, T = Body(kind), From = at, Pos = at, Jump = 1f });

        // ------------------------------------------------------------------ mỗi khung hình

        public void Step(float dt, int edge, float s, Vector3 pet, float speed)
        {
            Glance = Near = null;
            foreach (Hidden h in _hidden) Hide(h, dt, edge, s, pet);
            if (_trail.Count == 0 || (pet - _trail[0]).magnitude > Crumb)
            {
                _trail.Insert(0, pet);
                if (_trail.Count > 60) _trail.RemoveAt(_trail.Count - 1);
            }
            for (int i = _friends.Count - 1; i >= 0; i--)
                if (Walk(_friends[i], i, dt, speed, pet))
                {
                    Free(_friends[i].T);
                    _friends.RemoveAt(i);
                }
        }

        private void Hide(Hidden h, float dt, int edge, float s, Vector3 pet)
        {
            if (h.Found || h.Gone) return;
            float ahead = h.H.S - s;
            bool near = h.H.Edge == edge && ahead < Seen && ahead > -2.5f;
            if (!near)
            {
                if (h.T == null) return;
                Free(h.T);
                h.T = null;
                h.Gone = h.H.Edge != edge || ahead < 0f;   // đi qua rồi: hôm khác gặp
                return;
            }
            if (h.T == null)
            {
                h.T = Body(h.H.Kind);
                Side(h, pet);
            }
            // thò ra 3,2 giây, thụt vào 1,4 giây; thò ra chậm vừa đủ nhìn thấy, thụt vào nhanh
            h.Clock += dt;
            float beat = h.Clock % 4.6f;
            bool peek = beat < 3.2f;
            if (peek && beat - dt <= 0f) Side(h, pet);
            float was = h.Out;
            h.Out = Mathf.MoveTowards(h.Out, peek ? 1f : 0f, dt * (peek ? 2.2f : 4f));
            Vector3 at = Place(h, pet, out Vector3 side);
            h.T.localPosition = at;
            Vector3 look = pet - at;
            look.y = 0f;
            if (look.sqrMagnitude > 1e-4f) h.T.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(0f, 0f, -14f * h.Side * h.Out);
            h.T.localScale = Vector3.one * (HideScale * (1f + 0.05f * Mathf.Sin(h.Clock * 9f) * h.Out));
            float far = (pet - at).magnitude;
            if (ahead > 1.5f) Near = at;
            if (was < 0.5f && h.Out >= 0.5f && far < 13f)
            {
                Sfx.Play(SoundId.BushRustle, 0.1f, Random.Range(1.3f, 1.6f));
                if (!_told)
                {
                    _told = true;
                    FirstPeek?.Invoke();
                }
            }
            if (h.Out > 0.6f && far < 8f) Glance = _stage.TransformPoint(at + Vector3.up * 0.2f);
            if (h.Out > 0.7f && (h.Glint -= dt) <= 0f)   // ánh mắt lấp lánh cho dễ thấy
            {
                h.Glint = Random.Range(0.7f, 1.3f);
                _fx?.Twinkle(_stage.TransformPoint(at + Vector3.up * 0.5f + side * 0.1f), new Color(1f, 0.95f, 0.7f, 0.9f), 0.2f, 0.7f);
            }
        }

        /// <summary>Thò ra phía nào: phía gần đường mòn hơn nhìn từ chỗ bé.</summary>
        private void Side(Hidden h, Vector3 pet)
        {
            Vector3 c = Cover(h), view = c - pet;
            var right = new Vector3(view.z, 0f, -view.x);
            System.Numerics.Vector2 p = _map.Edges[h.H.Edge].Point(h.H.S);
            h.Side = Vector3.Dot(new Vector3(p.X - c.x, 0f, p.Y - c.z), right) >= 0f ? 1f : -1f;
        }

        /// <summary>Có bạn nấp phía trước: máy nghiêng về phía bạn ấy, không thì thò đầu ra ngoài khung hình chẳng ai thấy.</summary>
        public void Lean(WalkCamera rig, Vector3 near, System.Numerics.Vector2 pet, System.Numerics.Vector2 facing)
        {
            float turn = WalkScenic.Turn(facing, new System.Numerics.Vector2(near.x, near.z) - pet);
            rig.ScenicTime = 1.5f;
            rig.Scenic = Mathf.Clamp(turn * 0.92f, -WalkScenic.MostYaw, WalkScenic.MostYaw);
        }

        private static Vector3 Cover(Hidden h) => new Vector3(h.H.Cover.X, 0f, h.H.Cover.Y);

        private Vector3 Place(Hidden h, Vector3 pet, out Vector3 side)
        {
            Vector3 c = Cover(h), view = c - pet;
            view.y = 0f;
            view = view.sqrMagnitude > 1e-4f ? view.normalized : Vector3.forward;
            side = new Vector3(view.z, 0f, -view.x) * h.Side;
            float r = h.H.Cover.Z;
            Vector3 at = c + view * (0.12f + 0.35f * r) + side * Mathf.Lerp(Mathf.Max(0f, r - 0.16f), r + 0.12f, Mathf.SmoothStep(0f, 1f, h.Out));
            at.y = _map.FootY(at.x, at.z) - 0.05f * (1f - h.Out);
            return at;
        }

        /// <summary>1 bạn đi theo: bước trên vết chân bé, nhún theo nhịp. Trả true = đã chào tạm biệt xong.</summary>
        private bool Walk(Friend f, int i, float dt, float speed, Vector3 pet)
        {
            if (f.Bye >= 0f)
            {
                f.Bye += dt;
                f.T.localScale = Vector3.one * (Scale * Mathf.SmoothStep(1f, 0f, f.Bye / 0.6f));
                return f.Bye > 0.6f;
            }
            Vector3 want = Spot(i, pet, out Vector3 way);
            if (f.Jump < 1f)   // từ gốc cây nhảy 1 cú vòng cung ra sau lưng bé
            {
                f.Jump = Mathf.Min(1f, f.Jump + dt / 1.1f);
                float k = Mathf.SmoothStep(0f, 1f, f.Jump);
                f.Pos = Vector3.Lerp(f.From, want, k);
                f.T.localPosition = f.Pos + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.1f);
                f.T.localRotation = Quaternion.Euler(0f, f.Jump * 720f, 0f);
                f.T.localScale = Vector3.one * Mathf.Lerp(HideScale, Scale, k);
                if (f.Jump >= 1f) Sfx.Play(SoundId.Boing, 0.1f, 1.5f);
                return false;
            }
            Vector3 was = f.Pos;
            f.Pos = Vector3.Lerp(f.Pos, want, 1f - Mathf.Exp(-dt * 6f));
            Vector3 d = f.Pos - was;
            d.y = 0f;
            float go = Mathf.Clamp01(d.magnitude / Mathf.Max(1e-4f, dt) / 0.9f);
            f.Hop += dt * Mathf.Lerp(3f, 11f, go);
            if (f.Pop >= 0f && (f.Pop += dt) > 0.7f) f.Pop = -1f;
            float up = Mathf.Abs(Mathf.Sin(f.Hop)) * 0.075f * go + (f.Pop >= 0f ? 0.35f * Mathf.Sin(f.Pop / 0.7f * Mathf.PI) : 0f);
            float squash = 1f - 0.12f * (1f - Mathf.Abs(Mathf.Sin(f.Hop))) * go + 0.02f * Mathf.Sin(f.Hop * 2f) * (1f - go);
            f.T.localPosition = new Vector3(f.Pos.x, f.Pos.y + up, f.Pos.z);
            Vector3 face = go > 0.12f ? d : _cam != null && speed < 0.1f ? _stage.InverseTransformPoint(_cam.transform.position) - f.Pos : way;   // bé đứng lại thì cả bọn quay ra nhìn bạn
            face.y = 0f;
            if (face.sqrMagnitude > 1e-6f) f.T.localRotation = Quaternion.Slerp(f.T.localRotation, Quaternion.LookRotation(face) * Quaternion.Euler(0f, f.Pop >= 0f ? f.Pop / 0.7f * 360f : 0f, 0f), 1f - Mathf.Exp(-dt * 8f));
            f.T.localScale = new Vector3(2f - squash, squash, 2f - squash) * Scale;
            return false;
        }

        /// <summary>Chỗ của bạn thứ `i` trên vết chân bé, so le 2 bên.</summary>
        private Vector3 Spot(int i, Vector3 pet, out Vector3 way)
        {
            float want = Step0 + i * Gap, run = 0f;
            Vector3 at = pet;
            way = Vector3.forward;
            for (int k = 0; k + 1 < _trail.Count; k++)
            {
                Vector3 seg = _trail[k + 1] - _trail[k];
                float len = seg.magnitude;
                if (len < 1e-4f) continue;
                way = -seg / len;
                at = _trail[k + 1];
                if (run + len >= want)
                {
                    at = _trail[k] + seg * ((want - run) / len);
                    break;
                }
                run += len;
            }
            at += new Vector3(way.z, 0f, -way.x) * (i % 2 == 0 ? 0.17f : -0.17f);
            at.y = _map.FootY(at.x, at.z);
            return at;
        }

        // ------------------------------------------------------------------ chạm

        /// <summary>Chạm trúng bạn đang thò đầu (tìm ra) hoặc bạn đang đi theo (nhảy 1 cái). false = không trúng ai.</summary>
        public bool Tap(Vector2 screen, float dpi, out Vector3 at)
        {
            at = default;
            if (_cam == null) return false;
            foreach (Hidden h in _hidden)
            {
                if (h.T == null || h.Out < 0.3f || !Hit(h.T, screen, 52f * dpi, out at)) continue;
                h.Found = true;
                if (Staying >= MostFollow) _friends.Find(f => f.Bye < 0f).Bye = 0f;   // đoàn dài quá thì bạn tới trước về nghỉ
                _friends.Add(new Friend { Kind = h.H.Kind, T = h.T, From = h.T.localPosition, Pos = h.T.localPosition });
                h.T = null;
                _fx.Burst(at, GlowFx.Hdr(new Color(1f, 0.9f, 0.55f, 1f), 1.5f), 14, 1.6f, 0.1f, 0.9f, null, 0.4f, 2f, false, GlowShape.Star);
                _fx.Ring(at, new Color(1f, 0.95f, 0.75f, 0.7f), 0.2f, 1.6f, 0.5f);
                Found?.Invoke(h.H.Kind);
                return true;
            }
            foreach (Friend f in _friends)
            {
                if (f.Jump < 1f || f.Bye >= 0f || !Hit(f.T, screen, 34f * dpi, out at)) continue;
                f.Pop = 0f;
                Sfx.Play(SoundId.Boing, 0.16f, 1.3f + 0.05f * f.Kind);
                _fx.Burst(at, new Color(1f, 0.5f, 0.6f, 0.95f), 3, 0.6f, 0.1f, 0.9f, null, -0.4f, 1.5f, false, GlowShape.Heart, 0.5f);
                return true;
            }
            return false;
        }

        private bool Hit(Transform t, Vector2 screen, float least, out Vector3 at)
        {
            at = t.TransformPoint(new Vector3(0f, 0.17f, 0f));
            Vector3 p = _cam.WorldToScreenPoint(at);
            if (p.z <= 0f) return false;
            float r = Mathf.Max(least, (_cam.WorldToScreenPoint(at + _cam.transform.right * 0.22f) - p).magnitude);
            return (new Vector2(p.x, p.y) - screen).magnitude < r;
        }
    }
}
