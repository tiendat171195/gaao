using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G72 — sân khấu của hoạt cảnh cận mặt (HuntScene.Cine): bé + phông năng lượng (shader PawAI/Cine) + đất tối dưới chân + hạt sáng riêng nằm chung 1
    /// layer, trong cảnh máy CHỈ vẽ layer này. Nhờ vậy không cây, đá, quái nào che mặt bé, bé khỏi phải dời chỗ, và trận đang đứng yên không tốn tải.
    /// Kèm đèn sân khấu (số chung _PawAICine* trong PawAIModelCoat.hlsl) và gió mạnh cho lông bay. Trả lại hết khi <see cref="Hide"/>.
    /// </summary>
    public sealed class HuntCineStage
    {
        /// <summary>Layer chưa ai dùng (30 = GardenBuilder.TapOnlyLayer).</summary>
        public const int Layer = 29;

        private const float Far = 24f;   // phông cách máy
        private static readonly int KeyId = Shader.PropertyToID("_PawAICineKey"), RimId = Shader.PropertyToID("_PawAICineRim"), DirId = Shader.PropertyToID("_PawAICineDir"),
                                    WindId = Shader.PropertyToID("_PawAIWind"), TId = Shader.PropertyToID("_T"), BurstId = Shader.PropertyToID("_Burst"),
                                    MidId = Shader.PropertyToID("_Mid"), GlowId = Shader.PropertyToID("_Glow"), AspectId = Shader.PropertyToID("_Aspect");

        private readonly Transform _root, _back, _floor;
        private readonly Material _backMat, _floorMat;
        private readonly GlowFx _g;
        private readonly List<KeyValuePair<GameObject, int>> _moved = new List<KeyValuePair<GameObject, int>>();
        private HunterView _pet;
        private Camera _cam;
        private BattleElement _el;
        private ElementPalette _pal;
        private HuntCine _cine;
        private Vector3 _face, _mid;
        private Vector4 _wind0;
        private float _clock, _acc, _acc2, _acc3, _acc4, _jolt, _eyeGap = 0.16f;
        private bool _wasEyes;
        private int _mask0;

        public HuntCineStage(Transform parent)
        {
            _root = new GameObject("CineStage").transform;
            _root.SetParent(parent, false);
            Shader sh = Shader.Find("PawAI/Cine");
            if (sh != null && sh.isSupported)
            {
                _backMat = new Material(sh) { name = "CineBack" };
                _floorMat = new Material(sh) { name = "CineFloor", renderQueue = 2506 };
                _floorMat.SetFloat("_Floor", 1f);
                _floorMat.SetFloat("_Src", (float)BlendMode.SrcAlpha);
                _floorMat.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
                Mesh quad = Quad();
                _back = Panel("Back", quad, _backMat);
                _floor = Panel("Floor", quad, _floorMat);
            }
            _g = GlowFx.Create(_root, 700);
            Put(_root, Layer, null);
            _root.gameObject.SetActive(false);
        }

        public bool On => _cine != null;

        private Transform Panel(string name, Mesh mesh, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private static Mesh Quad()
        {
            var m = new Mesh { name = "CineQuad" };
            m.SetVertices(new List<Vector3> { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            m.SetTriangles(new List<int> { 0, 2, 1, 0, 3, 2 }, 0);
            m.RecalculateBounds();
            return m;
        }

        private static void Put(Transform t, int layer, List<KeyValuePair<GameObject, int>> note)
        {
            note?.Add(new KeyValuePair<GameObject, int>(t.gameObject, t.gameObject.layer));
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) Put(t.GetChild(i), layer, note);
        }

        // ================================================================== lên / xuống sân khấu

        public void Show(HuntCine cine, HunterView pet, BattleElement el, ElementPalette pal, Camera cam)
        {
            if (On) Hide();
            _cine = cine;
            _pet = pet;
            _cam = cam;
            _el = el;
            _pal = pal;
            _clock = Random.Range(0f, 20f);
            _acc = _acc2 = _acc3 = _acc4 = _jolt = 0f;
            _root.gameObject.SetActive(true);
            _g.Clear();
            _moved.Clear();
            Put(pet.transform, Layer, _moved);
            _wind0 = Shader.GetGlobalVector(WindId);
            _mask0 = cam.cullingMask;
            cam.cullingMask = 1 << Layer;
            if (_backMat != null)
            {
                Look(out Vector4 deep, out float main, out float core, out float mode);
                foreach (Material m in new[] { _backMat, _floorMat })
                {
                    m.SetVector("_Deep", deep);
                    m.SetVector("_Main", Vec(_el == BattleElement.Fire ? new Color(2.7f, 0.5f, 0.05f) : _el == BattleElement.Light ? new Color(2.6f, 1.25f, 0.3f) : pal.Main, main));   // phủ kín màn thì phải đậm màu hơn hạt sáng, kẻo lửa ngả vàng, ánh sáng ngả xám
                    m.SetVector("_Core", Vec(pal.Core, core));
                    m.SetFloat("_Mode", mode);
                }
            }
            Find(1f);
            _wasEyes = true;
        }

        /// <summary>Phông mỗi hệ: màu tối nhất, thân / lõi giữ lại bao nhiêu phần bảng màu hạt sáng (phông phủ kín màn nên phải dịu hơn hạt).</summary>
        private void Look(out Vector4 deep, out float main, out float core, out float mode)
        {
            main = 0.42f;
            core = 0.6f;
            mode = (int)_el;
            switch (_el)
            {
                case BattleElement.Fire: deep = new Vector4(0.022f, 0.003f, 0.002f, 1f); mode = 1f; main = 0.36f; core = 0.5f; break;
                case BattleElement.Water: deep = new Vector4(0.002f, 0.014f, 0.045f, 1f); mode = 2f; break;
                case BattleElement.Light: deep = new Vector4(0.014f, 0.012f, 0.05f, 1f); mode = 3f; main = 0.3f; core = 0.5f; break;   // vàng trên nền chàm đêm mới rực, vàng trên nâu thì xỉn
                case BattleElement.Steel: deep = new Vector4(0.012f, 0.016f, 0.028f, 1f); mode = 4f; break;
                case BattleElement.Shadow: deep = new Vector4(0.008f, 0.001f, 0.02f, 1f); mode = 5f; main = 0.6f; break;
                default: deep = new Vector4(0.035f, 0.006f, 0.03f, 1f); mode = 0f; main = 0.3f; core = 0.45f; break;
            }
            if (_cine.Kind == CineKind.Storm) mode = 0f;   // Bão nét: vệt lao, tô theo màu hệ
        }

        private static Vector4 Vec(Color c, float k) => new Vector4(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary>Trả layer, máy, đèn, gió như cũ (lúc chiêu nổ, hoặc rời màn giữa chừng).</summary>
        public void Hide()
        {
            if (!On) return;
            foreach (KeyValuePair<GameObject, int> kv in _moved)
                if (kv.Key != null) kv.Key.layer = kv.Value;
            _moved.Clear();
            if (_cam != null) _cam.cullingMask = _mask0;
            Shader.SetGlobalVector(KeyId, Vector4.zero);
            Shader.SetGlobalVector(RimId, Vector4.zero);
            Shader.SetGlobalVector(WindId, _wind0);
            _g.Clear();
            if (_root != null) _root.gameObject.SetActive(false);
            _cine = null;
        }

        /// <summary>Rời màn săn: bỏ vật liệu tự tạo.</summary>
        public void Dispose()
        {
            Hide();
            if (_backMat != null) Object.Destroy(_backMat);
            if (_floorMat != null) Object.Destroy(_floorMat);
        }

        // ================================================================== máy quay

        /// <summary>Mặt bé ở đâu (giữa 2 mắt), giữa thân ở đâu; `k` = bám nhanh cỡ nào (1 = ngay).</summary>
        private void Find(float k)
        {
            Vector3 f, m = _pet.transform.position + Vector3.up * 0.4f;
            if (_pet.Avatar is SpeciesAvatar sa && sa.Eyes(out Vector3 l, out Vector3 r))
            {
                f = (l + r) * 0.5f;
                _eyeGap = Mathf.Clamp(Vector3.Distance(l, r), 0.05f, 0.6f);
            }
            else f = _pet.Avatar != null ? _pet.Avatar.HeadTop - Vector3.up * 0.15f : m;
            m.y = _pet.transform.position.y + (f.y - _pet.transform.position.y) * 0.62f;
            _face = Vector3.Lerp(_face, f, k);
            _mid = Vector3.Lerp(_mid, m, k);
        }

        /// <summary>"Bán kính đầu" để tính cỡ khung hình: khoảng cách 2 mắt (mọi model mèo mặt đều rộng cỡ 2 lần chừng này).</summary>
        private float Head => _eyeGap * 1.18f;

        /// <summary>Đặt máy theo kịch bản. Gọi trong LateUpdate.</summary>
        public void Shoot(float dt)
        {
            CineView v = _cine.View;
            bool eyes = _cine.OnEyes;
            Find(eyes != _wasEyes ? 1f : 1f - Mathf.Exp(-dt * (eyes ? 45f : 6f)));   // cú mắt: khóa chặt vào mắt; cú bung: máy theo trễ để thấy bé bật lên
            _wasEyes = eyes;
            Vector3 fwd = _pet.Forward, right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 aim = Vector3.Lerp(_face, _mid, v.Aim);
            float aspect = Mathf.Clamp(_cam.aspect, 0.3f, 0.8f), tan = Mathf.Tan(v.Fov * 0.5f * Mathf.Deg2Rad);
            float dist = v.Wide * Head * 0.5f / (tan * aspect);
            // bé to xác (Ultimate): lùi thêm cho lọt cả người lẫn vương miện giữa 2 dải đen
            dist = Mathf.Max(dist, 0.72f * (_face.y - _pet.transform.position.y + Head * 2.4f) / tan * Mathf.Clamp01(v.Aim * 2.5f));
            float a = v.Around * Mathf.Deg2Rad, up = v.Up * Mathf.Deg2Rad;
            Vector3 dir = (fwd * Mathf.Cos(a) + right * Mathf.Sin(a)) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
            Vector3 eye = aim + dir * dist;
            float ground = _pet.transform.position.y;
            eye.y = Mathf.Max(eye.y, ground + Head * 1.5f);   // đủ cao để còn thấy vòng phép dưới chân
            _jolt = Mathf.Max(0f, _jolt - dt * 2.6f);
            float shake = _jolt * _jolt * 0.05f * dist, t = _clock * 34f;
            eye += new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.37f + 1f), Mathf.Sin(t * 0.83f + 2f)) * shake;
            Quaternion look = Quaternion.LookRotation(aim - eye) * Quaternion.Euler(v.Lift * v.Fov * 0.5f, 0f, v.Roll);
            _cam.transform.SetPositionAndRotation(eye, look);
            _pet.Gaze(eyes ? eye : (Vector3?)null);   // mắt bé khóa vào ống kính
            _cam.fieldOfView = v.Fov;
            Dress(v, eye, look);
        }

        /// <summary>Phông, đất, đèn, gió theo góc máy vừa đặt.</summary>
        private void Dress(CineView v, Vector3 eye, Quaternion look)
        {
            Vector3 fwd = look * Vector3.forward, right = Vector3.Cross(Vector3.up, fwd).normalized, up = Vector3.Cross(fwd, right);
            float burst = _cine.Burst01, h = 2f * Far * Mathf.Tan(v.Fov * 0.5f * Mathf.Deg2Rad), w = h * _cam.aspect, roll = Mathf.Abs(v.Roll) * Mathf.Deg2Rad;
            float bw = (w * Mathf.Cos(roll) + h * Mathf.Sin(roll)) * 1.06f, bh = (h * Mathf.Cos(roll) + w * Mathf.Sin(roll)) * 1.06f;   // tấm phông đứng thẳng, máy nghiêng vẫn phủ kín
            if (_back != null)
            {
                _back.SetPositionAndRotation(eye + fwd * Far, Quaternion.LookRotation(fwd, up));
                _back.localScale = new Vector3(bw, bh, 1f);
                Vector3 d = _face - eye;
                d *= Far / Mathf.Max(0.01f, Vector3.Dot(d, fwd));
                _backMat.SetVector(MidId, new Vector4(0.5f + Vector3.Dot(d, right) / bw, 0.5f + Vector3.Dot(d, up) / bh, 0f, 0f));
                _backMat.SetFloat(AspectId, bw / bh);
                _backMat.SetFloat(TId, _clock);
                _backMat.SetFloat(BurstId, burst);
                _backMat.SetFloat(GlowId, _cine.OnEyes ? 0.7f : 1.2f);
                Vector3 at = _pet.transform.position;
                _floor.SetPositionAndRotation(new Vector3(at.x, at.y + 0.006f, at.z), Quaternion.Euler(90f, 0f, 0f));
                _floor.localScale = Vector3.one * (Head * 80f);
                _floorMat.SetFloat(TId, _clock);
                _floorMat.SetFloat(BurstId, burst);
            }
            // đèn chính: trên cao, lệch về phía máy đang đứng; bung thì lóe lên
            float side = v.Around >= 0f ? -1f : 1f, on = Mathf.Clamp01(_cine.Time / 0.06f), glint = _cine.Glint01;
            Vector3 key = (-fwd * 0.75f + right * (0.6f * side) + Vector3.up * 0.7f).normalized;
            Color tone = Color.Lerp(new Color(1.25f, 1.16f, 1.05f), Soft(_pal.Main) * 1.6f, 0.28f + 0.3f * burst);
            float lit = 1f + 0.55f * burst + 0.4f * glint;
            Shader.SetGlobalVector(DirId, new Vector4(key.x, key.y, key.z, 0f));
            Shader.SetGlobalVector(KeyId, new Vector4(tone.r * lit, tone.g * lit, tone.b * lit, on));
            Shader.SetGlobalVector(RimId, Vec(_pal.Main, 1.1f + 1.3f * burst + 0.5f * glint));
            Vector3 blow = (right * -side - fwd * (1.4f * burst)).normalized;   // gió tạt ngang lông, lúc bung thổi từ sau tới
            Shader.SetGlobalVector(WindId, new Vector4(blow.x, 0f, blow.z, _cine.OnEyes ? 0.55f : 0.9f + 0.9f * burst));
        }

        private static Color Soft(Color c)
        {
            float m = Mathf.Max(0.01f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            return new Color(c.r / m, c.g / m, c.b / m);
        }

        // ================================================================== hạt sáng

        private Vector3 CamRight => _cam.transform.right;
        private Vector3 CamUp => _cam.transform.up;
        private Vector3 CamFwd => _cam.transform.forward;
        private Vector3 Feet => _pet.transform.position + Vector3.up * 0.02f;

        private static int Rate(ref float acc, float perSecond, float dt)
        {
            acc += perSecond * dt;
            int n = (int)acc;
            acc -= n;
            return n;
        }

        private static Vector3 Ball(float r) => GlowFx.RandomDirection() * (r * Mathf.Sqrt(Random.value));

        /// <summary>Hạt trôi quanh bé theo hệ: than hồng, bọt nước, sao + lông vũ, mảnh thép, khói tím, sao hồng.</summary>
        private Glow Mote(Vector3 at, float size, float rise)
        {
            var g = new Glow
            {
                Pos = at, Vel = Vector3.up * rise + Ball(0.35f), Size = size, EndSize = size * 0.4f, Life = Random.Range(0.45f, 0.95f), FadeIn = 0.2f, Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Main, 0.7f),
                Angle = Random.Range(0f, 360f), Spin = Random.Range(-160f, 160f),
            };
            switch (_el)
            {
                case BattleElement.Fire:
                    g.Shape = Random.value < 0.35f ? GlowShape.Flame : GlowShape.Dot;
                    g.Vel *= 1.5f;
                    if (g.Shape == GlowShape.Flame) { g.Size *= 2.6f; g.Color = GlowFx.Hdr(_pal.Main, 0.6f); g.Angle = Random.Range(-15f, 15f); g.Spin = 0f; g.Opacity = 0.2f; }
                    break;
                case BattleElement.Water:
                    g.Shape = Random.value < 0.45f ? GlowShape.Ring : GlowShape.Dot;
                    if (g.Shape == GlowShape.Ring) { g.Size *= 2.2f; g.EndSize = g.Size * 1.2f; }
                    break;
                case BattleElement.Light:
                    g.Shape = Random.value < 0.25f ? GlowShape.Feather : GlowShape.Star;
                    g.Size *= g.Shape == GlowShape.Feather ? 3.4f : 2f;
                    if (g.Shape == GlowShape.Feather) { g.Vel = Vector3.down * 0.4f + Ball(0.4f); g.Life *= 1.5f; }
                    break;
                case BattleElement.Steel:
                    g.Shape = Random.value < 0.4f ? GlowShape.Shard : GlowShape.Spark;
                    g.Size *= 2f;
                    if (Random.value < 0.3f) g.EndColor = GlowFx.Hdr(_pal.Edge, 0.8f);
                    break;
                case BattleElement.Shadow:
                    if (Random.value < 0.3f) { g.Shape = GlowShape.Smoke; g.Size *= 7f; g.EndSize = g.Size * 1.8f; g.Color = GlowFx.Hdr(_pal.Main, 0.5f); g.EndColor = GlowFx.Hdr(_pal.Main, 0.1f); g.Opacity = 0.4f; }
                    else g.Shape = GlowShape.Dot;
                    break;
                default:
                    g.Shape = GlowShape.Star;
                    g.Size *= 2f;
                    break;
            }
            return g;
        }

        /// <summary>Mỗi khung hình trong cảnh (gọi từ Update, trước Shoot).</summary>
        public void Tick(float dt)
        {
            _clock += dt;
            float R = Head;
            if (_cine.Frozen && Time.deltaTime > 0f)
            {
                // bụi hệ quanh mặt + vài đốm nhòe trôi sát ống kính (chiều sâu như phim)
                for (int n = Rate(ref _acc, _cine.OnEyes ? 26f : 60f, dt); n > 0; n--) _g.Emit(Mote(_mid + Ball(R * (_cine.OnEyes ? 3f : 5f)) - CamFwd * R, R * 0.13f, R * 3f));
                for (int n = Rate(ref _acc2, 7f, dt); n > 0; n--)
                    _g.Emit(new Glow
                    {
                        Pos = Vector3.Lerp(_cam.transform.position, _face, 0.32f) + CamRight * Random.Range(-1.1f, 1.1f) * R + CamUp * Random.Range(-1.8f, 1.8f) * R, Vel = CamUp * R * Random.Range(0.5f, 1.6f),
                        Size = R * Random.Range(0.35f, 0.8f), EndSize = R * 0.5f, Life = 0.7f, FadeIn = 0.35f, Color = GlowFx.Hdr(_pal.Main, 0.16f), EndColor = GlowFx.Hdr(_pal.Main, 0.1f),
                    });
            }
            if (_cine.OnEyes) Charge(dt, R);
            else if (_cine.Frozen) Aura(dt, R);
        }

        /// <summary>Cú máy mắt: năng lượng từ mép khung hình chảy về trán bé.</summary>
        private void Charge(float dt, float R)
        {
            for (int n = Rate(ref _acc3, 44f, dt); n > 0; n--)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 off = (CamRight * Mathf.Cos(a) + CamUp * Mathf.Sin(a)) * (R * Random.Range(3f, 4.6f)) + CamFwd * (R * Random.Range(0.4f, 1.6f));
                _g.Emit(new Glow
                {
                    Pos = _face + off, Vel = -off * 2.7f, Size = R * 0.09f, EndSize = R * 0.03f, Life = 0.34f, FadeIn = 0.2f, Color = _pal.Core, EndColor = _pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 7f,
                });
            }
        }

        /// <summary>Cú máy bung: cột năng lượng dựng sau lưng, vòng phép xoay dưới chân, bụi đất bốc lên.</summary>
        private void Aura(float dt, float R)
        {
            float k = Mathf.Clamp01((_cine.Time - _cine.Cut) / Mathf.Max(0.05f, _cine.BurstAt - _cine.Cut)), burst = _cine.Burst01;
            Vector3 back = CamFwd;
            back.y = 0f;
            back.Normalize();
            Vector3 feet = Feet, rear = feet + back * (R * 2.2f);
            float s = R * (4f + 9f * k + 5f * burst);
            _g.Draw(new Glow { Pos = feet + Vector3.up * 0.01f, Size = s, Color = GlowFx.Hdr(_pal.Main, 0.55f + 0.35f * burst), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 70f });
            _g.Draw(new Glow { Pos = feet + Vector3.up * 0.02f, Size = s * 0.62f, Color = GlowFx.Hdr(_pal.Core, 0.32f + 0.2f * burst), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = -_clock * 110f });
            float tall = R * (3f + 11f * k + 5f * burst);
            for (int i = -2; i <= 2; i++)
            {
                float wob = Mathf.Sin(_clock * (7f + i) + i * 2f), h = tall * (1f - 0.16f * Mathf.Abs(i)) * (1f + 0.08f * wob);
                Vector3 b = rear + CamRight * (i * R * (0.95f + 0.25f * burst));
                _g.Draw(new Glow
                {
                    Pos = b + Vector3.up * (h * 0.5f), Axis = Vector3.up * h, Size = R * (1.5f + 0.7f * burst), Color = GlowFx.Hdr(_pal.Main, (0.15f + 0.07f * burst) * k), Shape = GlowShape.Streak, Facing = GlowFacing.Axis,
                });
            }
            for (int n = Rate(ref _acc3, 46f * k, dt); n > 0; n--)   // vệt sáng vút lên quanh người
            {
                float a = Random.Range(0f, Mathf.PI * 2f), far = R * Random.Range(1.8f, 4.5f);
                Vector3 p = feet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * far;
                _g.Emit(new Glow
                {
                    Pos = p, Vel = Vector3.up * (R * Random.Range(12f, 26f)), Size = R * 0.07f, EndSize = R * 0.03f, Life = 0.42f, Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Main, 0.7f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                    Stretch = 9f,
                });
            }
            if (_cine.Kind == CineKind.Ultimate && (_el == BattleElement.Water || _el == BattleElement.None) && _cine.Time > _cine.BurstAt && _cine.Time < _cine.BurstAt + 0.45f)   // hệ nào gầm mới có vòng âm phóng về phía máy, và chỉ lúc đang gầm
                for (int n = Rate(ref _acc4, 9f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = _pet.Mouth, Vel = -CamFwd * (R * 5f), Size = R * 0.8f, EndSize = R * 7f, Life = 0.4f, Color = GlowFx.Hdr(_pal.Core, 0.34f), EndColor = GlowFx.Hdr(_pal.Main, 0.12f), Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
        }

        /// <summary>Các mốc: mắt lóe, bung.</summary>
        public void Cue(CueKind c)
        {
            float R = Head;
            switch (c)
            {
                case CueKind.Glint:
                    Spots(out Vector3 l, out Vector3 r);
                    foreach (Vector3 p0 in new[] { l, r })
                    {
                        Vector3 p = p0 - CamFwd * (R * 0.55f);
                        _g.Emit(new Glow { Pos = p, Size = R * 0.5f, EndSize = R * 1.7f, Life = 0.3f, Color = _pal.Core, EndColor = _pal.Main, Shape = GlowShape.Star, Angle = 0f, Spin = 60f });
                        _g.Emit(new Glow { Pos = p, Axis = CamRight * (R * 6.4f), Size = R * 0.16f, EndSize = R * 0.02f, Life = 0.34f, Color = _pal.Core, EndColor = _pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
                    }
                    break;
                case CueKind.Burst:
                    _jolt = 1f;
                    Boom(R);
                    if (_cine.Kind == CineKind.Storm) Claws(R);
                    else ByElement(R);
                    break;
            }
        }

        private void Spots(out Vector3 l, out Vector3 r)
        {
            if (_pet.Avatar is SpeciesAvatar sa && sa.Eyes(out l, out r)) return;
            l = _face - CamRight * (_eyeGap * 0.5f);
            r = _face + CamRight * (_eyeGap * 0.5f);
        }

        private void Boom(float R)
        {
            Vector3 c = _mid + CamFwd * R;
            _g.Flash(c, GlowFx.Hdr(_pal.Core, 0.3f), R * 7f, 0.12f);
            for (int i = 0; i < 3; i++) _g.Ring(c, GlowFx.Hdr(i == 1 ? _pal.Core : _pal.Main, 0.6f), R * 1.5f, R * (11f + 6f * i), 0.34f + 0.1f * i);
            _g.Emit(new Glow { Pos = Feet + Vector3.up * 0.02f, Size = R * 3f, EndSize = R * 26f, Life = 0.55f, Color = GlowFx.Hdr(_pal.Core, 0.6f), EndColor = GlowFx.Hdr(_pal.Main, 0.2f), Shape = GlowShape.Shock, Facing = GlowFacing.Ground });
            _g.Burst(c, _pal.Core, 34, R * 34f, R * 0.09f, 0.6f, _pal.Main, 0f, 1.6f, true);
            for (int i = 0; i < 3; i++)   // dải năng lượng quấn quanh người, mỗi dải 1 mặt phẳng nghiêng khác nhau (chân, ngực, trên đầu: chừa khuôn mặt)
            {
                float tilt = (i - 1) * 24f * Mathf.Deg2Rad;
                Vector3 u = CamRight * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt), v = Vector3.Cross(u, CamFwd * 0.35f + Vector3.up).normalized;
                _g.Arc(new ArcGlow { Center = _mid + Vector3.up * (R * (i == 0 ? -1.9f : i == 1 ? -1f : 3.4f)), U = u, V = v, Radius = R * (3.1f + 0.5f * i), From = 130f * i, To = 130f * i + 300f, Width = R * 0.55f, Sweep = 0.26f, Life = 0.62f, Color = GlowFx.Hdr(_pal.Core, 0.8f), EndColor = GlowFx.Hdr(_pal.Main, 0.6f) });
            }
            for (int i = 0; i < 12; i++) _g.Emit(Mote(_mid - CamFwd * (R * 1.2f) + Ball(R * 1.5f), R * 0.22f, R * Random.Range(4f, 12f)));
        }

        private void ByElement(float R)
        {
            Vector3 feet = Feet, back = CamFwd * (R * 2f);
            switch (_el)
            {
                case BattleElement.Fire:
                    for (int i = 0; i < 26; i++)
                        _g.Emit(new Glow { Pos = feet + back + CamRight * (R * Random.Range(-5f, 5f)), Vel = Vector3.up * (R * Random.Range(8f, 24f)), Size = R * Random.Range(1.4f, 3f), EndSize = R * 0.5f, Life = Random.Range(0.4f, 0.75f), Color = GlowFx.Hdr(_pal.Main, 0.42f), EndColor = GlowFx.Hdr(_pal.Edge, 0.4f), Shape = GlowShape.Flame, Angle = Random.Range(-14f, 14f), Opacity = 0.55f });
                    break;
                case BattleElement.Water:
                    for (int i = 0; i < 46; i++)   // vòng nước tóe lên quanh chân rồi rơi xuống
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        _g.Emit(new Glow { Pos = feet + d * (R * 2.4f), Vel = Vector3.up * (R * Random.Range(16f, 34f)) + d * (R * Random.Range(1f, 6f)), Size = R * Random.Range(0.1f, 0.2f), EndSize = R * 0.06f, Stretch = 4f, Life = Random.Range(0.55f, 0.95f), Gravity = R * 44f, Color = GlowFx.Hdr(_pal.Core, 0.9f), EndColor = GlowFx.Hdr(_pal.Main, 0.6f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    }
                    break;
                case BattleElement.Light:
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-60f, 60f, i / 8f) * Mathf.Deg2Rad;
                        Vector3 d = CamUp * Mathf.Cos(a) + CamRight * Mathf.Sin(a), from = _face + back;
                        _g.Beam(from, from + d * (R * Random.Range(12f, 18f)), GlowFx.Hdr(_pal.Core, 0.3f), R * Random.Range(0.5f, 1.3f), 0.6f, R * 0.1f, GlowFx.Hdr(_pal.Main, 0.2f));
                    }
                    for (int i = 0; i < 12; i++)
                        _g.Emit(new Glow { Pos = _face + back * 0.4f + Ball(R), Vel = GlowFx.RandomDirection() * (R * 12f) + Vector3.up * (R * 5f), Size = R * 0.7f, EndSize = R * 0.5f, Life = 0.8f, Drag = 3f, Gravity = R * 6f, Color = GlowFx.Hdr(_pal.Core, 0.7f), EndColor = GlowFx.Hdr(_pal.Main, 0.5f), Shape = GlowShape.Feather, Angle = Random.Range(0f, 360f), Spin = Random.Range(-240f, 240f) });
                    break;
                case BattleElement.Steel:
                    for (int i = 0; i < 26; i++)
                        _g.Emit(new Glow { Pos = _mid + back * 0.6f, Vel = GlowFx.RandomDirection() * (R * Random.Range(12f, 26f)), Size = R * Random.Range(0.3f, 0.75f), EndSize = R * 0.3f, Life = 0.7f, Drag = 1.6f, Color = GlowFx.Hdr(_pal.Core, 0.7f), EndColor = _pal.Main, Shape = GlowShape.Shard, Angle = Random.Range(0f, 360f), Spin = Random.Range(-500f, 500f), Opacity = 0.35f });
                    _g.Burst(_mid, _pal.Edge, 24, R * 26f, R * 0.06f, 0.6f, GlowFx.Hdr(_pal.Edge, 0.4f), R * 20f, 1f, true);
                    break;
                case BattleElement.Shadow:
                    for (int i = 0; i < 16; i++)
                        _g.Emit(new Glow { Pos = feet + back + Ball(R * 2f), Vel = GlowFx.RandomDirection() * (R * 7f) + Vector3.up * (R * 5f), Size = R * 1.6f, EndSize = R * 5f, Life = Random.Range(0.5f, 0.9f), Drag = 2f, Color = GlowFx.Hdr(_pal.Main, 0.45f), EndColor = GlowFx.Hdr(_pal.Main, 0.08f), Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 40f, Opacity = 0.55f });
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 p = _face + back + CamRight * (R * Random.Range(-5f, 5f)) + CamUp * (R * Random.Range(0f, 6f));
                        _g.Beam(p, p + (Ball(1f) + CamUp).normalized * (R * 5f), GlowFx.Hdr(_pal.Core, 0.8f), R * 0.5f, 0.24f);
                    }
                    break;
            }
        }

        /// <summary>Bão nét: 3 vết cào xé ngang màn, lóe trắng rồi vỡ thành tia.</summary>
        private void Claws(float R)
        {
            Vector3 c = _face - CamFwd * (R * 1.3f), d = (CamRight * 0.82f - CamUp * 0.57f).normalized, side = Vector3.Cross(CamFwd, d).normalized;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 o = c + side * (i * R * 1.15f) + d * (i * R * 0.35f);
                float len = R * (5.6f - 0.7f * Mathf.Abs(i));
                _g.Beam(o - d * len, o + d * len, GlowFx.Hdr(_pal.Main, 0.9f), R * 0.85f, 0.4f, R * 0.1f);
                _g.Beam(o - d * len, o + d * len, new Color(3.4f, 3.2f, 3.3f), R * 0.2f, 0.34f, R * 0.02f, _pal.Core);
                for (int k = 0; k < 7; k++)
                    _g.Emit(new Glow { Pos = o + d * (len * Random.Range(-0.9f, 0.9f)), Vel = (side * Random.Range(-1f, 1f) + d * 0.5f) * (R * 14f), Size = R * 0.08f, EndSize = R * 0.02f, Life = 0.4f, Drag = 2f, Color = _pal.Core, EndColor = _pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 5f });
            }
        }
    }
}
