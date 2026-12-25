using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đi vệ sinh trong vườn (16/12, Dat) — chỉ hình + chạm, luật ở <see cref="ToiletService"/>:
    ///  * góc cát góc trái phía sau (xa chỗ ăn): mặt cát có khối thật (<see cref="SandView"/> 24/12), đá rêu ôm phía sau, cào tre gác trên đá; bẩn thì có ụ cát bé vùi +
    ///    ruồi bay, chạm = cào tre kéo qua cào sạch; cát sạch thì chạm = bé chạy ra cào cát chơi rồi lấp lại;
    ///  * bé tỏ ý muốn đi (chưa quen góc cát): góc cát nhấp nháy, chạm góc cát = chỉ bé ra đó;
    ///  * bãi bé bậy trên cỏ: chạm để dọn (lấp lánh sạch); để lâu có ruồi bay vo ve.
    /// </summary>
    public sealed class GardenToilet : MonoBehaviour
    {
        private sealed class MessView
        {
            public ToiletMess Data;
            public Transform Root;
            public readonly List<Transform> Flies = new List<Transform>();
        }

        private ToiletService _toilet;
        private GardenHabits _habits;
        private Transform _corner, _rake;
        private SandView _sand;
        private GlowFx _fx;
        private Vector3 _rakeRest, _rakeFrom, _rakeScale = Vector3.one, _lastPrint;
        private Quaternion _rakeRestRot, _rakePull;
        private float _sweepT = -1f, _sweepX, _ringIn, _settleIn;
        private int _sweepRow;
        private bool _leftPaw;
        private readonly List<Transform> _sandFlies = new List<Transform>();
        private readonly List<MessView> _mess = new List<MessView>();
        private int _dirtShown = -1;
        private float _poll, _hintedAt = -999f;

        public bool Paused { get; set; }

        public static GardenToilet Create(Transform parent, ToiletService toilet, GardenHabits habits)
        {
            if (toilet == null) return null;
            var go = new GameObject("GardenToilet");
            go.transform.SetParent(parent, false);
            GardenToilet t = go.AddComponent<GardenToilet>();
            t._toilet = toilet;
            t._habits = habits;
            t.BuildCorner();
            if (habits != null)
            {
                habits.MessMade += t.OnMess;
                habits.Sand = () => t._sand;
            }
            t.Sync();
            return t;
        }

        private void OnDestroy()
        {
            if (_habits != null) _habits.MessMade -= OnMess;
        }

        // ------------------------------------------------------------------ dựng hình

        private void BuildCorner()
        {
            var at = new Vector3(GardenSpots.LitterBox.X, 0f, GardenSpots.LitterBox.Y);
            _corner = Prim.Group(transform, "SandCorner", at);
            // 24/12: mặt cát là lưới sống (SandBed); model Garden_SandCorner chỉ còn đá rêu + cào tre (phần "Rake", gốc ở đầu cào).
            // Đất quanh bãi vẫn là cát địa hình tô (GardenTerrain.MixAt) nên mép bãi tan vào cỏ
            _sand = SandView.Create(_corner);
            if (PropModels.Mount("Garden_SandCorner", _corner) is PropMount m) _rake = m.Part("Rake");
            else BuildStones();
            if (_rake != null)
            {
                _rakeRest = _rake.position;
                _rakeRestRot = _rake.rotation;
                _rakeScale = _rake.localScale;
                _rakePull = Quaternion.AngleAxis(61f, Vector3.up) * _rakeRestRot;   // cán đang chếch 29° so với trục Z: xoay về hướng kéo (sang phải)
            }
            for (int k = 0; k < 3; k++) _sandFlies.Add(Fly(_corner));
            var col = _corner.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.15f;   // 17/12: vùng chạm rộng hơn bãi cát một chút, dễ chạm
            col.center = new Vector3(0f, 0.2f, 0f);
            var tap = _corner.gameObject.AddComponent<TapHandle>();
            tap.Tapped = TapCorner;
            tap.Still = true;   // cả bãi nảy lên trông như đồ giả (Dat 24/12)
        }

        /// <summary>Viền đá + sỏi + cào bằng khối (dự phòng khi thiếu model; mặt cát do địa hình tô).</summary>
        private void BuildStones()
        {
            // vài hòn đá to nhỏ khác nhau, lún nửa dưới cát, chỉ ôm phía sau + 2 bên (phía trước để trống cho bé bước vào)
            float[] angles = { 0.15f, 0.55f, 0.95f, 1.35f, 1.62f, 2.05f, 2.5f, 2.95f, 3.3f };
            Color[] stone = { Prim.Hex("#A9A398"), Prim.Hex("#918B80"), Prim.Hex("#B9AF9C") };
            for (int k = 0; k < angles.Length; k++)
            {
                float a = angles[k];
                float big = 0.75f + 0.55f * Mathf.Abs(Mathf.Sin(k * 2.7f + 0.4f));
                float r = 1.02f + 0.08f * Mathf.Sin(k * 1.9f);
                var p = new Vector3(Mathf.Cos(a) * r, 0.025f * big, Mathf.Sin(a) * r * 0.92f);
                Prim.Make(PrimitiveType.Sphere, _corner, p, new Vector3(0.24f, 0.13f, 0.19f) * big, stone[k % 3], smoothness: 0.22f,
                          rotation: Quaternion.Euler(6f * Mathf.Sin(k), k * 41f, 4f * Mathf.Cos(k * 1.3f)));
            }
            // vài viên sỏi nhỏ lẫn trong cát
            for (int k = 0; k < 6; k++)
            {
                float a = k * 1.9f + 0.7f, r = 0.35f + 0.1f * (k % 3);
                Prim.Make(PrimitiveType.Sphere, _corner, new Vector3(Mathf.Cos(a) * r, 0.006f, Mathf.Sin(a) * r * 0.85f), new Vector3(0.05f, 0.022f, 0.04f),
                          stone[(k + 1) % 3], smoothness: 0.25f, rotation: Quaternion.Euler(0f, k * 59f, 0f));
            }
            // cái cào gỗ nhỏ dựng ở mép
            Transform rake = Prim.Group(_corner, "Rake", new Vector3(0.62f, 0f, 0.72f));   // dựa vào hòn đá mép sau bên phải
            rake.localRotation = Quaternion.Euler(0f, -35f, 24f);
            Prim.Make(PrimitiveType.Cylinder, rake, new Vector3(0f, 0.32f, 0f), new Vector3(0.025f, 0.32f, 0.025f), Prim.Hex("#B9865A"));
            Prim.Make(PrimitiveType.Cube, rake, new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.04f, 0.04f), Prim.Hex("#9A6B42"));
            for (int k = 0; k < 4; k++)
                Prim.Make(PrimitiveType.Cube, rake, new Vector3(-0.08f + k * 0.055f, -0.01f, 0f), new Vector3(0.012f, 0.05f, 0.012f), Prim.Hex("#9A6B42"));
        }

        private static Transform Fly(Transform parent)
        {
            Transform f = Prim.Make(PrimitiveType.Sphere, parent, Vector3.up * 0.4f, Vector3.one * 0.025f, Prim.Hex("#1C1C1C"), smoothness: 0.8f).transform;
            Collider c = f.GetComponent<Collider>();
            if (c != null) Destroy(c);
            f.gameObject.SetActive(false);
            return f;
        }

        /// <summary>Số ụ bé đã vùi đổi. Ụ bé vừa tự lấp xong (đã nằm sẵn trên cát) thì giữ nguyên hình; bạn đang cào thì để cái cào xóa dần.</summary>
        private void ShowDirt(int dirt)
        {
            int was = _dirtShown;
            _dirtShown = dirt;
            if (_sweepT >= 0f) return;
            if (dirt == was + 1 && _sand.Bed.Relief(SandBed.LumpSpot(Mathf.Min(dirt, SandBed.MaxLumps) - 1)) > 0.02f) return;
            _sand.Bed.Reset(dirt);
        }

        // ------------------------------------------------------------------ cào tre

        private const float PassSeconds = 0.4f, HopSeconds = 0.18f, BackSeconds = 0.5f, SweepScale = 1.3f, HeadUp = 0.048f;
        private static readonly float[] Rows = { 0.72f, 0.36f, 0f, -0.36f, -0.72f };

        /// <summary>Cào sạch: cái cào tre kéo từng đường từ trái sang phải, tới đâu ụ cát xẹp + rãnh mới hiện ra tới đó, xong gác lại lên hòn đá.</summary>
        private void StartSweep()
        {
            _sweepT = 0f;
            _sweepRow = -1;
        }

        private void Sweep(float dt)
        {
            float step = PassSeconds + HopSeconds, end = Rows.Length * step;
            _sweepT += dt;
            int row = Mathf.FloorToInt(_sweepT / step);
            if (row >= Rows.Length)   // gác cào về chỗ cũ
            {
                if (_sweepRow < Rows.Length)
                {
                    _sweepRow = Rows.Length;
                    _sand.Bed.Rake(-SandBed.HalfX, SandBed.HalfX);
                }
                float k = Mathf.Clamp01((_sweepT - end) / BackSeconds);
                k = k * k * (3f - 2f * k);
                if (_rake != null)
                {
                    _rake.position = Vector3.Lerp(_rakeFrom, _rakeRest, k) + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI));
                    _rake.rotation = Quaternion.Slerp(_rakePull, _rakeRestRot, k);
                    _rake.localScale = _rakeScale * Mathf.Lerp(SweepScale, 1f, k);
                }
                if (k >= 1f) _sweepT = -1f;
                return;
            }
            float z = Rows[row], half = 0.92f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - z * z / 0.9f));
            float u = Mathf.Clamp01((_sweepT - row * step - HopSeconds) / PassSeconds);
            if (row != _sweepRow)
            {
                _sweepRow = row;
                _sweepX = -half;
                _rakeFrom = _rake != null ? _rake.position : Vector3.zero;
            }
            float x = Mathf.Lerp(-half, half, u);
            Vector3 at = _sand.World(new System.Numerics.Vector2(x, z)) + Vector3.up * HeadUp;
            float stone = (new Vector2(x, z) - new Vector2(SandBed.Stones.X, SandBed.Stones.Y)).magnitude;
            at.y += 0.3f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.2f, stone));   // nhấc qua cụm đá
            if (u <= 0f)   // nhấc cào sang đầu đường mới
            {
                float h = Mathf.Clamp01((_sweepT - row * step) / HopSeconds);
                at = Vector3.Lerp(_rakeFrom, at, h) + Vector3.up * (0.2f * Mathf.Sin(h * Mathf.PI));
            }
            else
            {
                if (_sweepX <= -half) Sfx.PlayVaried(SoundId.Rake, 0.42f);
                _sand.Bed.Rake(_sweepX, x, z - 0.21f, z + 0.21f);
                _sweepX = x;
            }
            if (_rake == null) return;
            _rake.position = at;
            _rake.rotation = Quaternion.Slerp(_rake.rotation, _rakePull, 1f - Mathf.Exp(-dt * 14f));
            _rake.localScale = _rakeScale * SweepScale;
            if (u > 0f && u < 1f) _rakeFrom = at;
        }

        // ------------------------------------------------------------------ dấu chân

        /// <summary>Bé đi qua bãi: từng dấu chân lún xuống, lệch trái phải. Bé đi rồi thì cát tự trôi, dấu mờ dần.</summary>
        private void Prints(float dt)
        {
            Vector3? pet = _habits != null ? _habits.PetAt : null;
            if (pet.HasValue && _sand.Contains(pet.Value, 0.06f))
            {
                Vector3 step = pet.Value - _lastPrint;
                step.y = 0f;
                if (step.sqrMagnitude < 0.0121f) return;
                Vector3 side = Vector3.Cross(Vector3.up, step.normalized) * (_leftPaw ? 0.055f : -0.055f);
                _leftPaw = !_leftPaw;
                if (step.sqrMagnitude < 0.25f) _sand.Press(pet.Value + side);
                _lastPrint = pet.Value;
                _settleIn = 8f;
                return;
            }
            if ((_settleIn -= dt) > 0f) return;
            _settleIn = _sand.Bed.Settle(0.07f, _dirtShown) ? 1.5f : 20f;
        }

        private MessView BuildMess(ToiletMess m)
        {
            var mv = new MessView { Data = m };
            mv.Root = Prim.Group(transform, "Mess", new Vector3(m.X, 0f, m.Y));
            mv.Root.localRotation = Quaternion.Euler(0f, (m.X * 37f + m.Y * 53f) % 360f, 0f);
            SceneryUnity.Spawn(TrinketGen.Curl(1 + Mathf.Abs(Mathf.RoundToInt(m.X * 7f + m.Y * 3f)) % 5), mv.Root, "Curl", ShadowCastingMode.Off);
            for (int k = 0; k < 2; k++) mv.Flies.Add(Fly(mv.Root));
            var col = mv.Root.gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.35f;
            col.center = new Vector3(0f, 0.15f, 0f);
            mv.Root.gameObject.AddComponent<TapHandle>().Tapped = () => TapMess(mv);
            mv.Root.gameObject.AddComponent<PopIn>();
            return mv;
        }

        // ------------------------------------------------------------------ cập nhật

        private void OnMess(ToiletMess m)
        {
            _mess.Add(BuildMess(m));
            if (_toilet.MessCount <= 2 && _toilet.Learned < 0.5f)
                GardenUi.Toast("Bé đi bậy trên cỏ rồi, chạm để dọn. Lần sau bé tỏ ý muốn đi thì chạm góc cát để chỉ bé nhé", 4f);
        }

        /// <summary>Đọc lại từ dữ liệu: bãi trên cỏ (mở lại vườn vẫn còn), ụ cát vón ở góc cát.</summary>
        private void Sync()
        {
            ToiletData d = _toilet.Data;
            if (d == null) return;
            for (int i = _mess.Count - 1; i >= 0; i--)
                if (!d.Mess.Contains(_mess[i].Data))
                {
                    Destroy(_mess[i].Root.gameObject);
                    _mess.RemoveAt(i);
                }
            foreach (ToiletMess m in d.Mess)
            {
                bool shown = false;
                foreach (MessView mv in _mess) shown |= mv.Data == m;
                if (!shown) _mess.Add(BuildMess(m));
            }
            if (d.Dirt != _dirtShown) ShowDirt(d.Dirt);
        }

        private void Update()
        {
            if (Paused || _toilet == null) return;
            float dt = Time.deltaTime, t = Time.time;
            _poll -= dt;
            if (_poll <= 0f)
            {
                _poll = 2f;
                _toilet.Update();   // vệt bậy để lâu: bé bẩn dần, kém vui (không ốm)
                Sync();
            }
            bool signal = _habits != null && _habits.ToiletSignal && _toilet.Learned < 1f;
            if (signal)
            {
                if ((_ringIn -= dt) <= 0f)   // vòng sáng loang trên mặt cát
                {
                    _ringIn = 0.9f;
                    if (_fx == null) _fx = GlowFx.Create(transform, 12);
                    _fx.Emit(new Glow
                    {
                        Pos = _corner.position + Vector3.up * 0.1f, Color = new Color(1f, 0.86f, 0.45f), EndColor = new Color(1f, 0.75f, 0.35f), Size = 0.7f, EndSize = 2.3f, Life = 1.3f,
                        FadeIn = 0.2f, Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.25f,
                    });
                }
                if (t - _hintedAt > 60f && _toilet.Learned < 0.6f)
                {
                    _hintedAt = t;
                    GardenUi.Toast("Bé muốn đi vệ sinh: chạm góc cát để chỉ bé ra đó", 3f);
                }
            }
            if (_sweepT >= 0f) Sweep(dt);
            else Prints(dt);
            bool dirty = _toilet.SandDirty;
            for (int k = 0; k < _sandFlies.Count; k++) Buzz(_sandFlies[k], dirty, t, k);
            foreach (MessView mv in _mess)
            {
                bool flies = _toilet.Flies(mv.Data);
                for (int k = 0; k < mv.Flies.Count; k++) Buzz(mv.Flies[k], flies, t, k + 5);
            }
        }

        /// <summary>Ruồi bay vòng vo ve trên chỗ bẩn.</summary>
        private static void Buzz(Transform f, bool on, float t, int k)
        {
            if (f.gameObject.activeSelf != on) f.gameObject.SetActive(on);
            if (!on) return;
            float a = t * (3.1f + k * 0.7f) + k * 2.1f;
            f.localPosition = new Vector3(Mathf.Cos(a) * 0.22f, 0.28f + 0.08f * Mathf.Sin(t * 7f + k), Mathf.Sin(a * 1.3f) * 0.18f);
        }

        // ------------------------------------------------------------------ chạm

        private void TapCorner()
        {
            if (Paused || _sweepT >= 0f) return;
            if (_habits != null && _habits.ToiletSignal)   // bé đang muốn đi: chỉ bé ra góc cát
            {
                _toilet.Guide();
                Sfx.Play(SoundId.UiTap, 0.4f);
                GardenUi.Toast("Bé chạy ra góc cát rồi", 2f);
                return;
            }
            if (_toilet.Rake())
            {
                StartSweep();
                Sync();
                GardenUi.Toast("Đang cào sạch góc cát", 2f);
                return;
            }
            Sfx.Play(SoundId.UiTap, 0.3f);
            if (_habits != null && _habits.PlaySand()) return;   // cát sạch: bé chạy ra cào chơi, khỏi cần chữ
            float learned = _toilet.Learned;
            GardenUi.Toast(learned >= 1f ? "Góc cát sạch sẽ, bé đã quen tự ra đây đi vệ sinh" :
                           "Góc cát sạch sẽ · bé đang tập ra đây đi vệ sinh (" + Mathf.RoundToInt(learned * 100f) + "%)", 2.5f);
        }

        private void TapMess(MessView mv)
        {
            if (Paused) return;
            ToiletData d = _toilet.Data;
            int i = d != null ? d.Mess.IndexOf(mv.Data) : -1;
            if (i < 0 || !_toilet.Clean(i)) return;
            Sfx.Play(SoundId.Rake, 0.35f, 1.15f); Sfx.Play(SoundId.Sparkle, 0.3f);
            Vector3 p = mv.Root.position;
            FlyingFruit.Launch(transform, p + Vector3.up * 0.1f, p + Vector3.up * 0.7f, new Color(1f, 0.97f, 0.8f), 0f);
            Destroy(mv.Root.gameObject);
            _mess.Remove(mv);
        }
    }
}
