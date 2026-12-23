using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Không khí trên đường đi dạo (23/12, Dat: "thật hơn, mang tính khám phá chữa lành"):
    ///  * vệt nắng xiên qua tán cây ở rừng bạch dương, dương xỉ, rừng thông, rặng anh đào, hàng phong (hiện dần khi tới gần);
    ///  * sương sớm trên suối, ao; làn sương mỏng giữa thân cây; đứng ở mỏm đá lúc rạng đông thấy mây phủ kín thung lũng hồ;
    ///  * thác: bụi nước tung ở chân thác, hơi nước bay lên, bọt loang trên vũng;
    ///  * khói bếp từ mấy mái nhà bên hồ.
    /// Mọi thứ vẽ bằng tấm mềm trong 2 lô (sương + khói 1 lô, nắng 1 lô) + vài chục hạt nước khi đứng gần thác.
    /// </summary>
    public sealed class WalkAir : MonoBehaviour
    {
        private sealed class Shaft
        {
            public Vector3 Top;
            public float Width, Alpha, Ground, Show;
            public bool Want;
        }

        private struct Wisp
        {
            public Vector3 At;
            public float Size, Seed, Ground, Day;
        }

        private const int MaxShafts = 12, MaxSheets = 72;
        private const float ShaftReach = 24f, WispReach = 34f;
        private static readonly Rect Full = new Rect(0f, 0f, 1f, 1f);

        private readonly List<Shaft> _shafts = new List<Shaft>();
        private readonly List<Shaft> _live = new List<Shaft>();
        private readonly List<Wisp> _wisps = new List<Wisp>();
        private readonly List<Vector4> _streamSheets = new List<Vector4>();
        private WalkScene _scene;
        private WalkMap _map;
        private WalkSkyView _sky;
        private Camera _cam;
        private Transform _stage;
        private Material _shaftMat;
        private QuadBatch _shaftMesh, _mist;
        private GlowFx _fx;
        private Vector3 _foot, _out, _side;
        private float _pickIn, _drop, _spray, _ring;
        private bool _low;

        public static WalkAir Create(Transform stage, WalkScene scene, WalkSkyView sky, Camera cam)
        {
            var go = new GameObject("WalkAir");
            go.transform.SetParent(stage, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var a = go.AddComponent<WalkAir>();
            a._stage = stage;
            a._scene = scene;
            a._map = scene.Map;
            a._sky = sky;
            a._cam = cam;
            a._low = WalkWorld.LowEnd;
            a.Init();
            return a;
        }

        private void Init()
        {
            Shader shaft = Shader.Find("PawAI/SunShaft"), mist = Shader.Find("PawAI/Mist");
            if (!_low && shaft != null && shaft.isSupported)
            {
                BuildShafts();
                _shaftMat = new Material(shaft) { name = "Walk_SunShaft" };
                _shaftMesh = QuadBatch.Create(transform, "WalkShafts", _shaftMat, MaxShafts);
            }
            if (mist != null && mist.isSupported)
            {
                var mat = new Material(mist) { name = "Walk_Mist" };
                mat.SetTexture("_NoiseTex", SceneryUnity.WaterNoise);
                _mist = QuadBatch.Create(transform, "WalkMist", mat, MaxSheets);
                BuildSheets();
            }
            _fx = GlowFx.Create(transform, _low ? 60 : 130);
            NVec2 f = _map.FallsFoot + _map.FallsOut * 0.55f;
            _foot = new Vector3(f.X, _map.StreamLevel[0] + 0.02f, f.Y);
            _out = new Vector3(_map.FallsOut.X, 0f, _map.FallsOut.Y);
            _side = new Vector3(-_out.z, 0f, _out.x);
        }

        // ------------------------------------------------------------------ chọn chỗ

        /// <summary>Vệt nắng: mỗi cây ven đường ở khúc có tán che cho 1 vệt rơi về phía mặt đường.</summary>
        private void BuildShafts()
        {
            var rng = new System.Random(7717);
            foreach (SceneryItem it in _scene.Items)
            {
                if (it.Kind != PropKind.Tree) continue;
                float d = _map.PathDistance(it.Pos.X, it.Pos.Z, 11f, out int edge, out float s);
                if (edge < 0 || d > 10f) continue;
                WalkZone zone = WalkZones.At(edge, s);
                float want = zone == WalkZone.Pine ? 0.75f : zone == WalkZone.Fern || zone == WalkZone.Birch ? 0.7f : zone == WalkZone.Cherry || zone == WalkZone.Maple || zone == WalkZone.Oak ? 0.45f : 0f;
                if (rng.NextDouble() > want) continue;
                NVec2 on = _map.Edges[edge].Point(s, out _), to = on - new NVec2(it.Pos.X, it.Pos.Z);
                float len = Mathf.Max(0.01f, to.Length()), step = Mathf.Min(len, 0.7f + 1.6f * (float)rng.NextDouble());
                float high = (it.Tree == TreeKind.Pine ? 5.4f : it.Tree == TreeKind.Birch ? 4f : 3.1f) * Mathf.Clamp(it.Scale, 0.8f, 1.5f);
                float x = it.Pos.X + to.X / len * step, z = it.Pos.Z + to.Y / len * step;
                _shafts.Add(new Shaft
                {
                    Top = new Vector3(x, it.Pos.Y + high, z), Ground = _map.Height(x, z), Width = 0.55f + 0.75f * (float)rng.NextDouble(), Alpha = 0.55f + 0.45f * (float)rng.NextDouble(),
                });
            }
        }

        private void BuildSheets()
        {
            float total = _map.StreamCum[_map.StreamCum.Length - 1];
            for (float a = 1f; a < total; a += 4.6f)
            {
                NVec2 q = Along(a);
                _streamSheets.Add(new Vector4(q.X, _map.StreamLevelAt(a), q.Y, _map.StreamHalfAt(a) + 1.5f));
            }
            var rng = new System.Random(5521);
            for (int e = 0; e < _map.Edges.Count; e++)
                for (float s = 2f; s < _map.Edges[e].Length; s += 5.5f)
                {
                    WalkZone zone = WalkZones.At(e, s);
                    float day = zone == WalkZone.Pine ? 0.5f : zone == WalkZone.Fern || zone == WalkZone.Falls ? 0.42f : zone == WalkZone.Birch ? 0.2f : 0f;
                    NVec2 p = _map.Edges[e].Point(s, out NVec2 dir);
                    float off = (4f + 5f * (float)rng.NextDouble()) * (rng.NextDouble() < 0.5 ? -1f : 1f);
                    NVec2 q = p + new NVec2(-dir.Y, dir.X) * off;
                    if (_map.PathDistance(q.X, q.Y, 6f) < 2.8f) continue;
                    float g = _map.Height(q.X, q.Y), size = 2f + 1.6f * (float)rng.NextDouble();
                    _wisps.Add(new Wisp { At = new Vector3(q.X, g + 0.55f + 0.25f * size, q.Y), Size = size, Seed = (float)rng.NextDouble(), Ground = g, Day = day });
                }
        }

        private NVec2 Along(float s)
        {
            float[] cum = _map.StreamCum;
            int i = 0;
            while (i + 2 < cum.Length && cum[i + 1] < s) i++;
            float seg = cum[i + 1] - cum[i];
            return NVec2.Lerp(_map.Stream[i], _map.Stream[i + 1], seg > 1e-4f ? Mathf.Clamp01((s - cum[i]) / seg) : 0f);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_cam == null || _sky == null || dt <= 0f) return;
            Vector3 eye = _stage.InverseTransformPoint(_cam.transform.position), fwd = _stage.InverseTransformDirection(_cam.transform.forward);
            Shafts(dt, eye, fwd);
            Mist(eye, fwd);
            Falls(dt, eye);
        }

        private void LateUpdate() =>   // bọt loang ở vũng chân thác (shader nước); vườn đang dừng vẫn đẩy chỗ thác của vườn nên phải đè lại
            Shader.SetGlobalVector("_PawAIFall", new Vector4(_stage.position.x + _foot.x, _stage.position.y + _foot.y, _stage.position.z + _foot.z, 1f));

        private void OnDestroy() => Shader.SetGlobalVector("_PawAIFall", Vector4.zero);

        // ------------------------------------------------------------------ nắng

        private void Shafts(float dt, Vector3 eye, Vector3 fwd)
        {
            if (_shaftMesh == null) return;
            float on = _sky.Shafts;
            Light sun = _sky.Sun;
            bool show = on > 0.01f && sun != null;
            _shaftMesh.Visible = show;
            if (!show) return;
            if ((_pickIn -= dt) <= 0f)
            {
                _pickIn = 0.3f;
                foreach (Shaft s in _live) s.Want = false;
                foreach (Shaft s in _shafts)
                {
                    Vector3 to = s.Top - eye;
                    to.y = 0f;
                    float d = to.magnitude;
                    s.Want = d < ShaftReach && d > 2.4f && Vector3.Dot(to / d, fwd) > 0.35f;
                    if (s.Want && s.Show <= 0f && _live.Count < MaxShafts && !_live.Contains(s)) _live.Add(s);
                }
            }
            _shaftMat.SetFloat("_Intensity", on * 1.9f);
            _shaftMat.SetColor("_Color", Color.Lerp(sun.color, Color.white, 0.2f));
            Vector3 down = sun.transform.forward;
            if (down.y > -0.3f) down = new Vector3(down.x, -0.3f, down.z).normalized;   // nắng gần nằm ngang: vệt vẫn rơi xuống đất
            Vector3 cam = _cam.transform.position;
            _shaftMesh.Begin();
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Shaft s = _live[i];
                s.Show = Mathf.MoveTowards(s.Show, s.Want ? 1f : 0f, dt / 1.6f);
                if (s.Show <= 0f && !s.Want) { _live.RemoveAt(i); continue; }
                float len = Mathf.Min(9f, (s.Top.y - s.Ground) / -down.y);
                Vector3 a = _stage.TransformPoint(s.Top), b = a + down * len, axis = (b - a).normalized;
                Vector3 side = Vector3.Cross(axis, (cam - (a + b) * 0.5f).normalized);
                if (side.sqrMagnitude < 1e-4f) continue;
                side = side.normalized;
                Vector3 n = Vector3.Cross(side, axis), w = side * (s.Width * 0.5f);
                _shaftMesh.Add(b - w * 1.5f, b + w * 1.5f, a + w, a - w, Full, new Color(1f, 1f, 1f, s.Alpha * s.Show), n);
            }
            _shaftMesh.End();
        }

        // ------------------------------------------------------------------ sương, khói

        private void Mist(Vector3 eye, Vector3 fwd)
        {
            if (_mist == null) return;
            float dawn = _sky.DawnMist, smoke = Atmosphere.ChimneySmoke(_sky.Hour, _sky.Rain), dry = 1f - _sky.Rain;
            _mist.Begin();
            // thung lũng hồ nhìn từ mỏm đá
            NVec2 v = WalkValley.Of(eye.x, eye.z);
            if (v.X > -26f && v.X < 60f && Mathf.Abs(v.Y) < 60f) Valley(dawn, smoke);
            // trên suối, ao: lớp thấp ôm mặt nước, lớp cao mỏng loang ra bờ
            if (dawn > 0.01f)
            {
                foreach (Vector4 s in _streamSheets)
                {
                    float d = Flat(eye, s.x, s.z);
                    if (d > 38f) continue;
                    float near = 1f - Mathf.Clamp01((d - 26f) / 12f);
                    Sheet(new Vector3(s.x, s.y + 0.16f, s.z), Vector3.right, s.w, s.w, 0.3f * dawn * near, s.x * 0.13f);
                    if (d < 24f) Sheet(new Vector3(s.x, s.y + 0.5f, s.z), Vector3.right, s.w * 1.35f, s.w * 1.35f, 0.17f * dawn * near, s.z * 0.17f);
                }
                if (Flat(eye, _map.PondCenter.X, _map.PondCenter.Y) < 48f)
                    for (int i = 0; i < 3; i++)
                        Sheet(new Vector3(_map.PondCenter.X, _map.PondLevel + 0.14f + 0.3f * i, _map.PondCenter.Y), Vector3.right, _map.PondRadius * (1.05f + 0.25f * i), _map.PondRadius * (1.05f + 0.25f * i),
                              dawn * (0.34f - 0.08f * i), i * 0.37f);
            }
            // làn sương đứng giữa thân cây: sớm dày, ban ngày trong rừng còn rất mỏng
            foreach (Wisp w in _wisps)
            {
                float d = Flat(eye, w.At.x, w.At.z);
                if (d > WispReach || d < 6f || (w.At.x - eye.x) * fwd.x + (w.At.z - eye.z) * fwd.z < 0f) continue;
                float a = (0.3f * dawn + 0.1f * w.Day * dry * (1f - 0.5f * _sky.Night)) * Mathf.Clamp01((d - 6f) / 6f) * Mathf.Clamp01((WispReach - d) / 9f);
                if (a < 0.012f) continue;
                float sway = Mathf.Sin(Time.time * 0.11f + w.Seed * 20f);
                Puff(w.At + new Vector3(sway * 0.8f, 0f, Mathf.Cos(Time.time * 0.09f + w.Seed * 31f) * 0.8f), w.Size * 1.5f, w.Size * 0.62f, 0f, a, w.Seed, w.Ground);
            }
            // hơi nước bốc lên ở chân thác, ngày nào cũng có
            if (Flat(eye, _foot.x, _foot.z) < 34f)
                for (int i = 0; i < 7; i++)
                {
                    float life = 5.2f, t = Mathf.Repeat(Time.time / life + i / 7f, 1f), seed = Mathf.Repeat(i * 0.618f, 1f);
                    Vector3 p = _foot + _side * ((seed - 0.5f) * 2f) + _out * (0.2f + 0.9f * t) + Vector3.up * (0.25f + 1.5f * t);
                    float size = Mathf.Lerp(0.55f, 1.7f, t);
                    Puff(p, size, size, seed * 6f + t * 0.4f, 0.34f * Mathf.Clamp01(t * 6f) * Mathf.Pow(1f - t, 1.3f), seed, _foot.y);
                }
            _mist.End();
            _mist.Visible = _mist.Count > 0;
        }

        private void Valley(float dawn, float smoke)
        {
            Vector3 right = new Vector3(WalkValley.Right.X, 0f, WalkValley.Right.Y);
            Vector3 At(float u, float w, float y)
            {
                NVec2 q = WalkValley.At(u, w);
                return new Vector3(q.X, y, q.Y);
            }
            float lake = WalkValley.LakeLevel;
            if (dawn > 0.01f)   // rạng đông: biển mây đầy thung lũng, đỉnh ruộng bậc thang + ngọn cây nhô lên
            {
                Sheet(At(38f, 0f, lake + 0.4f), right, 30f, 15f, 0.55f * dawn, 0.11f, 0.4f);
                Sheet(At(41f, 2f, lake + 1.1f), right, 36f, 19f, 0.5f * dawn, 0.43f, 0.36f);
                Sheet(At(45f, -4f, lake + 1.9f), right, 42f, 23f, 0.5f * dawn, 0.77f, 0.31f);
                Sheet(At(50f, 5f, lake + 2.8f), right, 44f, 24f, 0.45f * dawn, 0.29f, 0.34f);
                Sheet(At(55f, -6f, lake + 3.8f), right, 42f, 23f, 0.36f * dawn, 0.61f, 0.28f);
                Sheet(At(62f, 8f, lake + 5.2f), right, 36f, 18f, 0.26f * dawn, 0.83f, 0.33f);
            }
            else Sheet(At(41f, 0f, lake + 0.7f), right, 28f, 13f, 0.09f * (1f - _sky.Rain), 0.11f, 0.35f);   // hơi nước mỏng trên hồ
            if (smoke < 0.03f) return;
            Vector3 wind = _sky.WindDirection;
            for (int k = 0; k < _scene.Smoke.Count; k++)
                for (int i = 0; i < 5; i++)
                {
                    float t = Mathf.Repeat(Time.time / 11f + i / 5f + k * 0.37f, 1f), seed = Mathf.Repeat(i * 0.618f + k * 0.31f, 1f);
                    System.Numerics.Vector3 c = _scene.Smoke[k];
                    Vector3 p = new Vector3(c.X, c.Y, c.Z) + Vector3.up * (3.6f * Mathf.Pow(t, 0.8f)) + wind * (2.4f * t * t);
                    float size = Mathf.Lerp(0.18f, 1.25f, t);
                    Puff(p, size, size, seed * 6f + t * 0.5f, 0.62f * smoke * Mathf.Clamp01(t * 8f) * Mathf.Pow(1f - t, 1.4f), seed, -100f);
                }
        }

        /// <summary>1 lớp sương nằm ngang (toạ độ trong cảnh), `x` = hướng cạnh dài, `scale` > 0 = vân to mềm như mây (nhỏ hơn = cuộn to hơn).</summary>
        private void Sheet(Vector3 c, Vector3 x, float halfX, float halfZ, float alpha, float seed, float scale = 0f)
        {
            if (alpha < 0.01f) return;
            Vector3 w = _stage.TransformPoint(c), a = x * halfX, b = new Vector3(-x.z, 0f, x.x) * halfZ;
            _mist.Add(w - a - b, w + a - b, w + a + b, w - a + b, Full, new Color(0.96f, 0.98f, 1f, alpha), new Vector3(Mathf.Repeat(seed, 1f), 1f, scale));
        }

        /// <summary>1 cụm hơi / khói quay về camera; tan dần khi xuống gần mặt đất `ground` (không bị đất cắt thành đường thẳng).</summary>
        private void Puff(Vector3 c, float halfW, float halfH, float roll, float alpha, float seed, float ground)
        {
            Transform cam = _cam.transform;
            Vector3 w = _stage.TransformPoint(c);
            Vector3 r = (cam.right * Mathf.Cos(roll) + cam.up * Mathf.Sin(roll)) * halfW, u = (cam.up * Mathf.Cos(roll) - cam.right * Mathf.Sin(roll)) * halfH;
            _mist.Add(w - r - u, w + r - u, w + r + u, w - r + u, Full, new Color(0.95f, 0.97f, 1f, alpha), new Vector3(seed, 0f, _stage.position.y + ground + FloorOffset));
        }

        /// <summary>Độ cao mặt đất gửi vào pháp tuyến z của tấm khói, cộng thêm để 0 vẫn nghĩa là "không mờ theo đất" (khớp PawAIMist.shader).</summary>
        private const float FloorOffset = 200f;

        private static float Flat(Vector3 a, float x, float z) => Mathf.Sqrt((a.x - x) * (a.x - x) + (a.z - z) * (a.z - z));

        // ------------------------------------------------------------------ thác

        private void Falls(float dt, Vector3 eye)
        {
            float d = Flat(eye, _foot.x, _foot.z);
            if (d > 30f) return;
            float rate = (_low ? 0.5f : 1f) * Mathf.Clamp01((30f - d) / 10f), lit = Mathf.Lerp(1f, 0.35f, _sky.Night);
            Color spray = new Color(0.88f * lit, 0.94f * lit, 0.99f * lit, 0.8f), gone = new Color(spray.r, spray.g, spray.b, 0f), foam = new Color(0.92f * lit, 0.96f * lit, 0.98f * lit, 0.5f);
            Vector3 foot = _stage.TransformPoint(_foot);
            _spray += 34f * rate * dt;
            for (int n = 0; _spray >= 1f && n < 5; n++)
            {
                _spray -= 1f;
                Vector2 k = Random.insideUnitCircle;
                _fx.Emit(new Glow
                {
                    Pos = foot + _side * Random.Range(-1.05f, 1.05f) + _out * Random.Range(-0.1f, 0.3f), Vel = _side * (k.x * 0.8f) + _out * (0.5f + 0.7f * Mathf.Abs(k.y)) + Vector3.up * Random.Range(0.9f, 2.3f),
                    Color = spray, EndColor = gone, Size = Random.Range(0.02f, 0.045f), EndSize = 0.012f, Life = Random.Range(0.4f, 0.75f), Gravity = 6.5f, Drag = 0.7f, Opacity = 0.5f,
                });
            }
            _drop += 9f * rate * dt;
            float top = _map.FallsTop - _map.StreamLevel[0];
            for (int n = 0; _drop >= 1f && n < 3; n++)   // giọt rơi theo màn nước
            {
                _drop -= 1f;
                _fx.Emit(new Glow
                {
                    Pos = foot + _side * Random.Range(-0.9f, 0.9f) - _out * 0.55f + Vector3.up * (top * Random.Range(0.5f, 0.95f)), Vel = _out * Random.Range(0.3f, 0.7f), Color = spray, EndColor = spray,
                    Size = 0.025f, EndSize = 0.016f, Life = 0.55f, Gravity = 9f, Drag = 0.2f, Opacity = 0.45f,
                });
            }
            _ring += 2.4f * rate * dt;
            if (_ring < 1f) return;
            _ring = 0f;
            Vector3 at = foot + _side * Random.Range(-0.8f, 0.8f) + _out * Random.Range(0.1f, 0.8f);
            at.y = foot.y + 0.012f;
            _fx.Ring(at, foam, 0.08f, Random.Range(0.45f, 0.8f), 1.7f, true);
        }
    }
}
