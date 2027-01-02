using System;
using PawAI.Core.Unity;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Camera vườn: nhìn chéo xuống, đi theo thú. Kéo đất = "nắm" mặt đất kéo đi (điểm dưới ngón tay luôn
    /// dính theo ngón tay). Thả tay ra một lúc thì camera tự quay lại theo thú.
    /// Phase 9.1: 2 ngón chụm / mở = zoom, 2 ngón xoay = xoay vườn, 2 ngón kéo lên / xuống = đổi góc nghiêng;
    /// máy tính: lăn chuột = zoom, giữ chuột phải kéo = xoay + nghiêng. Góc tính ở <see cref="CameraOrbit"/> (C# thuần).
    /// </summary>
    public sealed class GardenCamera : MonoBehaviour
    {
        public float FollowSharpness = 3f;
        public float ResumeDelay = 2.5f;

        /// <summary>Độ mượt khi đổi góc (lớn = bám tay sát hơn).</summary>
        public float ViewSharpness = 14f;

        private Camera _cam;
        private Transform _follow;
        private GardenLayout _layout;
        private Vector3 _focus;
        private bool _panning;
        private Vector3 _grab;
        private float _resumeAt;
        private CameraOrbit _orbit = new CameraOrbit();
        private float _yaw, _pitch, _distance;
        private bool _orbitDirty;

        // cảnh mở đầu (17/12): toàn cảnh vườn rồi lướt chậm về bé (<see cref="CameraIntro"/>)
        private float _introT = -1f, _introHold, _introGlide;
        private Vector3 _introFocus0;
        private float _introYaw0, _introPitch0, _introDist0;
        private bool _introHurried;

        // máy quay ngắm trời (26/12): pháo hoa, đèn trời. Góc thường vẫn chạy ngầm, ở đây chỉ pha từ góc thường sang góc ngắm rồi pha về.
        private Func<float, SkyPose> _shot;
        private float _shotT, _shotSeconds, _shotK, _shotOut, _baseFov = 40f;

        /// <summary>Lướt từ góc quen sang góc ngắm trời và lướt về (giây). Bạn kéo / chụm giữa chừng: về nhanh.</summary>
        public const float ShotIn = 1.7f, ShotBack = 1.9f, ShotHurry = 0.7f;

        /// <summary>Đang ở góc ngắm trời (kể cả lúc đang lướt sang / lướt về).</summary>
        public bool InShot => _shot != null;

        /// <summary>Góc camera vừa đổi xong (thả tay / thôi lăn chuột): GardenScene lưu vào cài đặt của máy.</summary>
        public Action<CameraOrbit> ViewChanged { get; set; }

        public CameraOrbit Orbit => _orbit;

        /// <summary>Đang chạy cảnh mở đầu (toàn cảnh → về bé).</summary>
        public bool InIntro => _introT >= 0f;

        /// <summary>Camera đang lùi xa hơn góc quen bao nhiêu mét vì cảnh mở đầu (sương lùi ra theo cho toàn cảnh khỏi mờ).</summary>
        public float IntroPush => InIntro ? Mathf.Max(0f, _distance - _orbit.Distance) : 0f;

        public void Init(Camera cam, Transform follow, GardenLayout layout, CameraOrbit orbit = null)
        {
            _cam = cam;
            _follow = follow;
            _layout = layout;
            if (cam != null) _baseFov = cam.fieldOfView;
            if (orbit != null) _orbit = orbit;
            _focus = follow != null ? follow.position : Vector3.zero;
            SnapView();
            Apply();
        }

        /// <summary>
        /// Cảnh mở đầu khi vừa mở game (17/12, Dat): camera đặt ngay ở toàn cảnh (nhìn vào `overviewFocus`, góc `yaw` / `pitch`, lùi `distance` m),
        /// đứng ngắm chút rồi lướt chậm về thứ đang theo (bé / trứng) đúng góc quen. Chạm / kéo / lăn chuột giữa chừng: lướt nốt nhanh.
        /// </summary>
        public void PlayIntro(Vector3 overviewFocus, float yaw, float pitch, float distance)
        {
            if (_cam == null) return;
            _introFocus0 = overviewFocus;
            _introYaw0 = yaw;
            _introPitch0 = pitch;
            _introDist0 = distance;
            _introHold = CameraIntro.HoldSeconds;
            _introGlide = CameraIntro.GlideSeconds;
            _introHurried = false;
            _introT = 0f;
            _focus = overviewFocus;
            _yaw = yaw;
            _pitch = pitch;
            _distance = distance;
            Apply();
        }

        /// <summary>Bỏ ngang cảnh mở đầu: lướt nốt về bé trong chớp mắt (không giật).</summary>
        public void HurryIntro()
        {
            if (!InIntro || _introHurried) return;
            _introHurried = true;
            _introFocus0 = _focus;
            _introYaw0 = _yaw;
            _introPitch0 = _pitch;
            _introDist0 = _distance;
            _introHold = 0f;
            _introGlide = CameraIntro.HurrySeconds;
            _introT = 0f;
        }

        /// <summary>
        /// Lướt sang góc ngắm trời: `pose(t)` = khung hình ở giây thứ t, giữ `seconds` giây rồi lướt về chỗ đang theo. Kéo / chụm / lăn chuột
        /// giữa chừng thì trả máy quay ngay cho bạn.
        /// </summary>
        /// held = cảnh tự chạy tới hết (màn pháo hoa có kịch bản): kéo / chụm / lăn chuột không trả máy quay, chỉ <see cref="FinishShot"/> mới trả.
        public void PlayShot(Func<float, SkyPose> pose, float seconds, bool held = false)
        {
            if (_cam == null || pose == null) return;
            _shotHeld = held;
            HurryIntro();
            _shot = pose;
            _shotT = 0f;
            _shotSeconds = seconds;
            _shotOut = ShotBack;
        }

        private bool _shotHeld;

        /// <summary>Cảnh có kịch bản đã chạy xong: cắt thẳng về góc quen rồi lùi nhẹ ra (lướt từ sát mặt đất lên thì máy quét qua ngọn cây, mái nhà).</summary>
        public void FinishShot()
        {
            if (_shot == null) return;
            _shot = null;
            _shotHeld = false;
            _shotK = 0f;
            _settle = 1f;
        }

        private float _settle;

        /// <summary>Thôi ngắm trời, lướt nhanh về góc quen. force = dừng cả cảnh đang giữ (vào trận, lễ tiến hóa).</summary>
        public void EndShot(bool force = false)
        {
            if (_shot == null || (_shotHeld && !force)) return;
            _shotHeld = false;
            _shotSeconds = Mathf.Min(_shotSeconds, _shotT);
            _shotOut = ShotHurry;
        }

        private void UpdateShot()
        {
            _settle = Mathf.MoveTowards(_settle, 0f, Time.deltaTime / 1.1f);
            if (_shot == null) return;
            _shotT += Time.deltaTime;
            bool leaving = _shotT >= _shotSeconds;
            _shotK = Mathf.MoveTowards(_shotK, leaving ? 0f : 1f, Time.deltaTime / (leaving ? _shotOut : ShotIn));
            if (leaving && _shotK <= 0f) _shot = null;
        }

        private void UpdateIntro()
        {
            if (Input.touchCount > 0 || Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
                HurryIntro();
            _introT += Time.deltaTime;
            IntroPose p = CameraIntro.Pose(_introT, _introHold, _introGlide, _introYaw0, _introPitch0, _introDist0, _orbit.Yaw, _orbit.Pitch, _orbit.Distance);
            Vector3 target = _follow != null ? _follow.position : _introFocus0;
            _focus = Vector3.LerpUnclamped(_introFocus0, target, p.FocusK);
            _yaw = p.Yaw;
            _pitch = p.Pitch;
            _distance = p.Distance;
            if (p.Done)
            {
                _introT = -1f;
                _resumeAt = 0f;
            }
            Apply();
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            if (InIntro)
            {
                UpdateIntro();
                return;
            }
            ApplyCine();
            if (_cineOn) _panning = false;
            if (!_panning && (_cineOn || Time.time >= _resumeAt) && _follow != null)
                _focus = Vector3.Lerp(_focus, _follow.position, 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime));
            float k = 1f - Mathf.Exp(-ViewSharpness * Time.deltaTime);
            _yaw = Mathf.LerpAngle(_yaw, _orbit.Yaw, k);
            _pitch = Mathf.Lerp(_pitch, _orbit.Pitch, k);
            _distance = Mathf.Lerp(_distance, _orbit.Distance, k);
            UpdateShot();
            Apply();
        }

        // ---- lễ tiến hóa (26/12): máy lướt lại gần bé, hạ thấp cho thấy hoa nở, xong thì về góc quen
        private float _cine, _cineHalf = 1f, _cineUp;
        private bool _cineOn;

        /// <summary>Gọi mỗi khung trong lễ: khung hình ngang vừa đủ thấy `half` mét mỗi bên quanh bé, nhìn vào điểm cao `up` mét trên chân bé.</summary>
        public void Cine(float half, float up)
        {
            EndShot(true);   // đang ngắm trời thì thôi, lễ tiến hóa quan trọng hơn
            _cineOn = true;
            _cineHalf = half;
            _cineUp = up;
        }

        public void EndCine() => _cineOn = false;

        private void ApplyCine()
        {
            _cine = Mathf.MoveTowards(_cine, _cineOn ? 1f : 0f, Time.deltaTime / 1.6f);
            float wide = Mathf.Tan(_baseFov * 0.5f * Mathf.Deg2Rad) * Mathf.Max(0.2f, _cam.aspect);
            _cineDistance = Mathf.Min(_distance, Mathf.Max(2.4f, _cineHalf / Mathf.Max(0.05f, wide)));
        }

        private float _cineDistance;

        public void BeginPan(Vector2 screen)
        {
            if (InIntro)   // đang lướt về bé: không nắm đất kéo, chỉ lướt nốt nhanh
            {
                _panning = false;
                HurryIntro();
                return;
            }
            if (InShot)   // đang ngắm trời: kéo = trả máy quay về, chưa nắm đất
            {
                _panning = false;
                EndShot();
                return;
            }
            _panning = GroundPoint(screen, out _grab);
        }

        public void PanTo(Vector2 screen)
        {
            if (!_panning || !GroundPoint(screen, out Vector3 p)) return;
            _focus = Clamp(_focus + (_grab - p));
            Apply();   // sau khi dời, điểm _grab lại nằm dưới ngón tay
        }

        public void EndPan()
        {
            if (!_panning) return;   // chưa nắm được đất (vd. kéo lúc cảnh mở đầu): không bắt camera chờ
            _panning = false;
            _resumeAt = Time.time + ResumeDelay;
        }

        /// <summary>Có lệnh mới cho thú: camera theo thú ngay.</summary>
        public void ResumeFollow() => _resumeAt = 0f;

        /// <summary>Đổi thứ camera đi theo (thú, trứng, khu tưởng niệm...).</summary>
        public void SetFollow(Transform follow)
        {
            _follow = follow;
            _panning = false;
            ResumeFollow();
        }

        // ------------------------------------------------------------------ zoom / xoay / đổi góc (Phase 9.1)

        /// <summary>Lăn chuột (máy tính).</summary>
        public void Wheel(float notches)
        {
            if (Mathf.Abs(notches) < 0.01f) return;
            HurryIntro();   // cảnh mở đầu lướt về góc mới luôn
            EndShot();
            _orbit.Wheel(notches);
            _orbitDirty = true;
        }

        /// <summary>Giữ chuột phải kéo (máy tính).</summary>
        public void OrbitDrag(Vector2 deltaPx)
        {
            if (deltaPx.sqrMagnitude < 0.01f) return;
            HurryIntro();
            EndShot();
            _orbit.OrbitDrag(new NVec2(deltaPx.x, deltaPx.y), new NVec2(Screen.width, Screen.height));
            _orbitDirty = true;
        }

        public void BeginTwoFinger(Vector2 a, Vector2 b)
        {
            if (_panning) EndPan();
            HurryIntro();
            EndShot();
            _orbit.BeginTwoFinger(a.ToNumerics(), b.ToNumerics());
        }

        public void MoveTwoFinger(Vector2 a, Vector2 b)
        {
            _orbit.MoveTwoFinger(a.ToNumerics(), b.ToNumerics(), Screen.height);
            if (_orbit.Mode != TwoFingerMode.Undecided) _orbitDirty = true;
        }

        public void EndTwoFinger()
        {
            if (!_orbit.TwoFingerActive) return;
            _orbit.EndTwoFinger();
            CommitView();
        }

        /// <summary>Thôi chỉnh (thả chuột phải / hết lăn chuột): báo lưu góc mới.</summary>
        public void CommitView()
        {
            if (!_orbitDirty) return;
            _orbitDirty = false;
            ViewChanged?.Invoke(_orbit);
        }

        /// <summary>Về góc mặc định (hòm thư).</summary>
        public void ResetView()
        {
            _orbit.Reset();
            _orbitDirty = true;
            CommitView();
        }

        /// <summary>
        /// Điểm trên mặt đất nằm dưới vị trí màn hình. Phase 21: dò theo địa hình thật (đồi, sân sau, đáy hồ) — bước 0,4 m dọc tia rồi chia đôi
        /// cho chính xác; vườn phẳng cũ: mặt phẳng y = 0.
        /// </summary>
        public bool GroundPoint(Vector2 screen, out Vector3 point)
        {
            Ray ray = _cam.ScreenPointToRay(screen);
            if (GardenGround.Terrain != null && TerrainHit(ray, out point)) return true;
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d))
            {
                point = ray.GetPoint(d);
                return true;
            }
            point = default;
            return false;
        }

        private static bool TerrainHit(Ray ray, out Vector3 point)
        {
            float prev = 0f;
            for (float t = 0.4f; t < 140f; t += 0.4f)
            {
                Vector3 p = ray.GetPoint(t);
                if (p.y > GardenGround.Height(p.x, p.z)) { prev = t; continue; }
                float lo = prev, hi = t;
                for (int i = 0; i < 12; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    Vector3 m = ray.GetPoint(mid);
                    if (m.y > GardenGround.Height(m.x, m.z)) lo = mid;
                    else hi = mid;
                }
                point = ray.GetPoint(hi);
                return true;
            }
            point = default;
            return false;
        }

        private Vector3 Clamp(Vector3 f)
        {
            if (_layout == null) return f;
            f.x = Mathf.Clamp(f.x, _layout.Min.X + 2f, _layout.Max.X - 2f);
            f.z = Mathf.Clamp(f.z, _layout.Min.Y + 1f, _layout.Max.Y - 3f);
            f.y = GardenGround.Height(f.x, f.z);   // Phase 21: kéo camera đi theo độ cao địa hình
            return f;
        }

        private void SnapView()
        {
            _yaw = _orbit.Yaw;
            _pitch = _orbit.Pitch;
            _distance = _orbit.Distance;
        }

        /// <summary>Lướt giữa 2 chỗ đứng theo đường vòng quanh bé (lướt thẳng thì có lúc máy xuyên qua người bé hoặc nhìn đi đâu).</summary>
        private static Vector3 AroundPet(Vector3 a, Vector3 b, Vector3 around, float k)
        {
            if (k <= 0f) return a;
            if (k >= 1f) return b;
            Vector3 p = a - around, q = b - around;
            float turn = Mathf.DeltaAngle(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg) * k;
            float flat = Mathf.Lerp(Mathf.Sqrt(p.x * p.x + p.z * p.z), Mathf.Sqrt(q.x * q.x + q.z * q.z), k);
            float yaw = Mathf.Atan2(p.x, p.z) + turn * Mathf.Deg2Rad;
            return around + new Vector3(Mathf.Sin(yaw) * flat, Mathf.Lerp(p.y, q.y, k), Mathf.Cos(yaw) * flat);
        }

        private void Apply()
        {
            float cine = _cine * _cine * (3f - 2f * _cine);
            Quaternion rot = Quaternion.Euler(Mathf.Lerp(_pitch, Mathf.Min(_pitch, 21f), cine), _yaw, 0f);
            Vector3 eye = _focus + Vector3.up * Mathf.Lerp(0.5f, _cineUp, cine) + rot * new Vector3(0f, 0f, -Mathf.Lerp(_distance, _cineDistance, cine) * (1f - 0.24f * _settle * _settle));
            if (cine > 0f) eye.y = Mathf.Max(eye.y, GardenGround.Height(eye.x, eye.z) + 0.5f);   // hạ thấp thì đừng chui vào đồi
            float fov = _baseFov;
            if (_shot != null && _shotK > 0f)
            {
                SkyPose p = _shot(_shotT);
                float k = CameraIntro.Ease(_shotK);
                eye = AroundPet(eye, new Vector3(p.Eye.X, p.Eye.Y, p.Eye.Z), _focus, k);
                rot = Quaternion.Slerp(rot, Quaternion.Euler(p.Pitch, p.Yaw, 0f), k);
                fov = Mathf.Lerp(fov, p.Fov, k);
            }
            _cam.fieldOfView = fov;
            _cam.transform.SetPositionAndRotation(eye, rot);
            ShadowRange.Fit(_cam, _focus.y);   // bóng đổ vừa khít khung nhìn: bóng lá trên cỏ nét
        }

        /// <summary>Sang màn khác (đấu, đi dạo) hoặc rời vườn: trả tầm bóng về mặc định.</summary>
        private void OnDisable()
        {
            if (_shot != null)   // vào trận / đi dạo giữa lúc ngắm trời: trả ống kính + góc quen ngay (màn sau nhớ lại góc này)
            {
                _shot = null;
                _shotHeld = false;
                _shotK = 0f;
                if (_cam != null) Apply();
            }
            ShadowRange.Reset();
        }
    }
}
