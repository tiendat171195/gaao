using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>Mọi thứ máy quay cần biết trong 1 khung hình.</summary>
    public struct ShowFrame
    {
        /// <summary>Chân bé, đích bé đang chạy tới (thế giới), hướng mặt (độ), bé cao bao nhiêu (m).</summary>
        public Vector3 Pet, Goal;
        public float PetYaw, PetTall;

        /// <summary>Bé sắp quay mặt về hướng nào (độ). NaN = quay về phía bạn: máy đứng yên chờ bé quay lại.</summary>
        public float FaceYaw;

        /// <summary>Đèn trời đang ở đâu (chỉ dùng khi IsLantern) và màn diễn đang ở giây nào.</summary>
        public Vector3 Lantern;
        public bool IsLantern;
        public float T;

        public float Aspect;
    }

    /// <summary>
    /// Đạo diễn máy quay của màn pháo hoa / đèn trời (2/1, Dat: "tap ko dismiss mà chỉ thay đổi góc nhìn. Auto chạy cảnh theo kịch bản"). Mặc định cắt góc theo kịch bản;
    /// bạn chạm là đổi lần lượt Mặt bé → Sau lưng bé → Bầu trời → Từ trên cao → Tự động; kéo thì xoay nhìn quanh. Không thao tác nào làm tắt màn diễn.
    /// Góc nào cũng tự né cây, nhà, bụi để bé không bị che. C# thuần.
    /// </summary>
    public sealed class ShowDirector
    {
        /// <summary>Các góc bạn chọn được, theo thứ tự chạm. Auto = để kịch bản tự cắt.</summary>
        private static readonly ShowCam[] Picks = { ShowCam.Keep, ShowCam.Face, ShowCam.Back, ShowCam.Sky, ShowCam.High };

        /// <summary>Lia sang góc mới trong chừng này giây nếu 2 chỗ đứng gần nhau; xa hơn CutOver mét thì cắt cảnh luôn.</summary>
        public const float Glide = 0.75f, CutOver = 5f;

        private readonly IReadOnlyList<ShowBlocker> _blockers;
        private readonly Vector2 _min, _max;
        private readonly Func<float, float, float> _ground;

        private int _pick;
        private ShowCam _cam;
        private int _serial = -1;
        private float _side = 1f, _turn, _close = 1f;      // chọn lúc cắt sang góc mới rồi giữ nguyên: máy không nhảy qua nhảy lại giữa cảnh
        private Vector3 _focus;
        private float _faceYaw;
        private SkyPose _from, _now;
        private float _blend = 1f;
        private bool _started, _backIsSky;
        private ShowFrame _last;
        private float _lookYaw, _lookPitch, _idle = 99f, _held, _dodged = 99f;

        public ShowDirector(ShowPlaces places, Func<float, float, float> ground)
        {
            _blockers = places.Blockers;
            _min = places.Min;
            _max = places.Max;
            _ground = ground;
        }

        /// <summary>Đang để kịch bản tự cắt góc.</summary>
        public bool Auto => _pick == 0;

        /// <summary>Góc đang xem.</summary>
        public ShowCam Now => _cam;

        public static string NameOf(ShowCam c)
        {
            switch (c)
            {
                case ShowCam.Face: return "Mặt bé";
                case ShowCam.Back: return "Sau lưng bé";
                case ShowCam.Sky: return "Bầu trời";
                case ShowCam.High: return "Từ trên cao";
                default: return "Tự động";
            }
        }

        /// <summary>Bạn chạm: sang góc kế tiếp, bỏ qua góc trùng với hình đang xem. Trả tên góc mới.</summary>
        public string Tap()
        {
            int next = (_pick + 1) % Picks.Length;
            for (int i = 0; i < 2 && next != 0 && (Picks[next] == (_backIsSky ? ShowCam.Sky : _cam) || (Picks[next] == ShowCam.Back && _started && NoBack(_last))); i++) next = (next + 1) % Picks.Length;
            _pick = next;
            _lookYaw = _lookPitch = 0f;
            return NameOf(Picks[_pick]);
        }

        /// <summary>Bạn kéo ngón tay (phần màn hình, ngang / dọc): xoay nhìn quanh. Thả tay một lúc thì máy tự trả về.</summary>
        public void Drag(float dx, float dy)
        {
            _lookYaw = Clamp(_lookYaw - dx * 70f, -75f, 75f);
            _lookPitch = Clamp(_lookPitch + dy * 45f, -18f, 18f);
            _idle = 0f;
        }

        /// <summary>Khung hình lúc này. want / serial = góc kịch bản muốn (ShowRunner).</summary>
        public SkyPose Step(float dt, ShowCam want, int serial, in ShowFrame real)
        {
            ShowCam cam = Picks[_pick] == ShowCam.Keep ? want : Picks[_pick];
            ShowFrame f = real;
            float left = Vector3.Distance(real.Goal, real.Pet);
            if (cam == ShowCam.Face && left > 0.45f && left < 2.5f) f.Pet = real.Goal;   // quay mặt: đặt máy theo chỗ bé sắp đứng, không thì bé chạy đâm vào ống kính
            bool cut = cam != _cam || (Auto && serial != _serial) || !_started;
            _serial = serial;
            _last = real;
            Vector3 head = f.Pet + new Vector3(0f, f.PetTall * 0.62f, 0f);
            _idle += dt;
            if (_idle > 1.6f)
            {
                float back = (float)Math.Exp(-2.2f * dt);
                _lookYaw *= back;
                _lookPitch *= back;
            }
            Heading(cut ? 360f : 75f * dt, cut ? 0.5f : 1f, f);
            if (cut)
            {
                _cam = cam;
                _focus = head;
                _faceYaw = float.IsNaN(f.FaceYaw) ? f.PetYaw : f.FaceYaw;
                _backIsSky = cam == ShowCam.Back && NoBack(f);
                Choose(cam, f);
            }
            else
            {
                Vector3 lead = cam == ShowCam.Side && Vector3.DistanceSquared(f.Goal, f.Pet) > 0.36f ? new Vector3(_run.X, 0f, _run.Y) * (0.25f + 0.25f * f.PetTall) : Vector3.Zero;   // đón đầu lúc bé chạy
                _focus = Vector3.Lerp(_focus, head + lead, 1f - (float)Math.Exp(-(cam == ShowCam.Side ? 16f : 6f) * dt));
            }
            _held += dt;
            _dodged += dt;
            if (cut) _held = 0f;
            bool dodge = !cut && _started && Blocked(cam, f);   // bé chạy làm máy sắp chui vào vòm / bụi / nhà, hay bị cây che: cắt sang chỗ đứng khác ngay
            if (dodge)
            {
                _focus = head;
                _held = _dodged = 0f;
                _backIsSky = cam == ShowCam.Back && NoBack(f);
                Choose(cam, f);
            }
            if (!cut && !float.IsNaN(f.FaceYaw))   // bé xoay người: máy vòng theo thật êm
            {
                float d = f.FaceYaw - _faceYaw;
                d -= 360f * (float)Math.Round(d / 360f);
                _faceYaw += d * (1f - (float)Math.Exp(-1.8f * dt));
            }
            SkyPose pose = Frame(cam, f);
            if (cut && _started)
            {
                _from = _now;
                _blend = Vector3.Distance(_from.Eye, pose.Eye) > CutOver || Across(_from.Eye, pose.Eye, head) || Bumps(_from.Eye, pose.Eye, f) ? 1f : 0f;
            }
            if (dodge) _blend = 1f;
            _started = true;
            if (_blend < 1f)
            {
                _blend = Math.Min(1f, _blend + dt / Glide);
                pose = Mix(_from, pose, SkyStage.Ease(_blend));
            }
            return _now = pose;
        }

        // ------------------------------------------------------------------ dựng từng góc

        /// <summary>Chỗ máy đang đứng có còn dùng được không. Mới cắt xong chưa đầy 1 giây thì chỉ cắt lại khi máy thật sự chui vào vật.</summary>
        private bool Blocked(ShowCam cam, in ShowFrame f)
        {
            if (cam != ShowCam.Face && cam != ShowCam.Side && cam != ShowCam.Back || (cam == ShowCam.Back && _backIsSky)) return false;
            if (_held < 0.35f || _dodged < 1.3f) return false;   // né liên tục thì hình giật
            float now = Score(Eye(cam, f, _turn + _lookYaw, _close, _side), f);
            if (now < (_held > 1f ? 3f : 6f)) return false;
            float turn = _turn, close = _close, side = _side;
            float best = Choose(cam, f);
            _turn = turn;
            _close = close;
            _side = side;
            return best < now - 2f || (cam == ShowCam.Back && best > 2.4f);
        }

        /// <summary>Lúc cắt sang góc mới: thử các hướng quanh bé, lấy hướng gần ý muốn nhất mà không bị che.</summary>
        private float Choose(ShowCam cam, in ShowFrame f)
        {
            _turn = 0f;
            _close = 1f;
            _side = 1f;
            if (cam != ShowCam.Face && cam != ShowCam.Back && cam != ShowCam.Side) return 0f;
            if (cam == ShowCam.Side)   // đứng về phía giữa vườn, nhìn ra: nền là cây và hồ chứ không phải hàng rào sát mặt
            {
                float a = Ahead(cam, f, 0f, 1f, 1f), b = Ahead(cam, f, 0f, 1f, -1f);
                _side = a <= b ? 1f : -1f;
            }
            float best = float.MaxValue;
            foreach (float near in new[] { 1f, 0.72f })
                for (int i = 0; i <= 14; i++)
                {
                    float turn = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 15f;
                    Vector3 eye = Eye(cam, f, turn, near, _side);
                    float score = Ahead(cam, f, turn, near, _side) + (cam == ShowCam.Back ? SkyBlocked(eye, f) : 0f) + Math.Abs(turn) / (cam == ShowCam.Back ? 50f : 90f) + (1f - near);
                    if (score >= best - 1e-4f) continue;
                    best = score;
                    _turn = turn;
                    _close = near;
                }
            return best;
        }

        /// <summary>Chấm cả quãng bé sắp chạy qua (máy chạy theo bé), chỗ càng gần càng quan trọng.</summary>
        private float Ahead(ShowCam cam, in ShowFrame f, float turn, float near, float side)
        {
            Vector3 eye = Eye(cam, f, turn, near, side);
            float bad = Score(eye, f);
            if (cam != ShowCam.Side) return bad;
            var way = new Vector2(f.Goal.X - f.Pet.X, f.Goal.Z - f.Pet.Z);
            float left = way.Length();
            ShowFrame g = f;
            for (int i = 1; i <= 3 && i * 1.3f < left; i++)
            {
                Vector2 d = way / left * (i * 1.3f);
                g.Pet = f.Pet + new Vector3(d.X, 0f, d.Y);
                bad += Score(eye + new Vector3(d.X, 0f, d.Y), g) * (0.8f - 0.2f * i);
            }
            return bad;
        }

        /// <summary>Từ chỗ đứng này nhìn ra chỗ pháo nổ có bị nhà, chòi, tán cây chắn mất trời không.</summary>
        private float SkyBlocked(Vector3 eye, in ShowFrame f)
        {
            var e = new Vector2(eye.X, eye.Z);
            Vector2 to = Target(f) - e;
            Vector2 near = e + Vector2.Normalize(to) * Math.Min(6f, to.Length());
            float bad = 0f;
            foreach (ShowBlocker b in _blockers)
                if (b.Tall > 2f && Gap(e, near, b.At) < b.Radius) bad += 2f;
            float off = YawOf(to) - YawOf(new Vector2(f.Pet.X, f.Pet.Z) - e);
            off -= 360f * (float)Math.Round(off / 360f);
            return bad + Math.Max(0f, Math.Abs(off) - 14f) / 6f;   // bé và chỗ nổ lệch nhau quá thì không lọt chung khung dọc
        }

        private float Score(Vector3 eye, in ShowFrame f)
        {
            var e = new Vector2(eye.X, eye.Z);
            var p = new Vector2(f.Pet.X, f.Pet.Z);
            float bad = 0f;
            if (e.X < _min.X + 0.3f || e.X > _max.X - 0.3f || e.Y < _min.Y + 0.3f || e.Y > _max.Y - 0.3f) bad += 2.5f;   // ra ngoài rào
            foreach (ShowBlocker b in _blockers)
            {
                if (b.Tall < 0.3f) continue;
                float eyeGap = Vector2.Distance(e, b.At) - b.Radius;
                if (eyeGap < 0.25f) bad += 6f;
                if (Vector2.Distance(p, b.At) < b.Radius)   // bé đang ở trong bụi: bụi không tính là che, nhưng phải nhìn từ phía miệng bụi (quay về hộp pháo)
                {
                    bad += 1.6f * (1f - Vector2.Dot(Vector2.Normalize(e - p), Vector2.Normalize(SkyStage.Spot - p)));
                    continue;
                }
                float off = Gap(e, p, b.At) - b.Radius;
                if (off < 0.05f) bad += b.Tall > 0.6f ? 3f : 1f;
            }
            return bad;
        }

        private Vector3 Eye(ShowCam cam, in ShowFrame f, float turn, float near, float side)
        {
            float tall = f.PetTall;
            Vector2 pet = new Vector2(_focus.X, _focus.Z), dir;
            float dist, up;
            switch (cam)
            {
                case ShowCam.Face:
                    dir = Dir(_faceYaw + 24f + turn);
                    dist = (0.75f + 1.75f * tall) * near;
                    up = 0.18f + 0.45f * tall;
                    break;
                case ShowCam.Side:
                {
                    var across = new Vector2(_run.Y, -_run.X) * side;
                    dir = Turn(Vector2.Normalize(across + _run * 0.45f), turn);   // chếch phía trước mặt: thấy mặt bé lúc chạy
                    dist = (2.3f + 1.9f * tall) * near;
                    up = 0.3f + 0.6f * tall;
                    break;
                }
                default:   // Back
                    dir = Turn(Vector2.Normalize(pet - Target(f)), turn);
                    dist = (1.2f + 1.5f * tall) * near;
                    up = 0.16f + 0.5f * tall;
                    break;
            }
            Vector2 e = pet + dir * dist;
            return new Vector3(e.X, Math.Max(_ground(e.X, e.Y) + 0.18f, f.Pet.Y + up), e.Y);
        }

        private Vector2 _run;

        /// <summary>Hướng bé đang chạy, xoay từ từ: bé bẻ lái hay sắp tới nơi thì máy không quét vòng theo.</summary>
        private void Heading(float most, float far, in ShowFrame f)
        {
            if (_run.LengthSquared() < 0.5f) _run = Dir(f.PetYaw);
            Vector2 way = new Vector2(f.Goal.X - f.Pet.X, f.Goal.Z - f.Pet.Z);
            if (way.Length() < far) return;
            float turn = YawOf(way) - YawOf(_run);
            turn -= 360f * (float)Math.Round(turn / 360f);
            _run = Dir(YawOf(_run) + Clamp(turn, -most, most));
        }

        /// <summary>Chỗ trên trời cần thấy (chiếu xuống đất): tâm các quả pháo, hoặc chiếc đèn.</summary>
        private static Vector2 Target(in ShowFrame f)
        {
            Vector2 t = f.IsLantern ? new Vector2(f.Lantern.X, f.Lantern.Z) : SkyStage.Spot + SkyStage.Away * SkyStage.BurstAway;
            return Vector2.DistanceSquared(t, new Vector2(f.Pet.X, f.Pet.Z)) < 0.04f ? t + SkyStage.Away * 0.5f : t;
        }

        /// <summary>Bé đứng gần như ngay dưới chỗ pháo nổ: từ sau lưng bé không ngước tới được, góc "Sau lưng" thành góc "Bầu trời" (bé vẫn ở trong khung).</summary>
        private bool NoBack(in ShowFrame f)
        {
            if (TooClose(f)) return true;
            float turn = _turn, close = _close, side = _side;
            float best = Choose(ShowCam.Back, f);
            _turn = turn;
            _close = close;
            _side = side;
            return best > 2.4f;   // hướng nào cũng bị nhà, chòi che
        }

        private static bool TooClose(in ShowFrame f) => !f.IsLantern && Vector2.Distance(Target(f), new Vector2(f.Pet.X, f.Pet.Z)) < 7.5f;

        private SkyPose Frame(ShowCam cam, in ShowFrame f)
        {
            if (cam == ShowCam.Back && _backIsSky) cam = ShowCam.Sky;
            float foot = _ground(SkyStage.Spot.X, SkyStage.Spot.Y);
            switch (cam)
            {
                case ShowCam.Face:
                {
                    SkyPose p = LookAt(Eye(cam, f, _turn + _lookYaw, _close, 1f), _focus + new Vector3(0f, f.PetTall * 0.06f, 0f), 40f);
                    return Aim(p.Eye, p.Yaw, p.Pitch - _lookPitch * 0.6f, p.Fov, f.Aspect);
                }
                case ShowCam.Side:
                {
                    Vector3 drift = f.IsLantern ? new Vector3(f.Lantern.X - _focus.X, 0f, f.Lantern.Z - _focus.Z) * 0.4f : Vector3.Zero;   // kéo khung nghiêng về phía chiếc đèn
                    if (drift.Length() > 1.1f) drift *= 1.1f / drift.Length();
                    SkyPose p = LookAt(Eye(cam, f, _turn + _lookYaw, _close, _side), _focus + drift + new Vector3(0f, f.PetTall * 0.25f + (f.IsLantern ? Clamp(0.24f * (f.Lantern.Y - f.Pet.Y), 0f, 1f) : 0f), 0f), f.IsLantern ? 60f : 50f);
                    return Aim(p.Eye, p.Yaw, p.Pitch - _lookPitch * 0.6f, p.Fov, f.Aspect);
                }
                case ShowCam.Back:
                {
                    Vector3 eye = Eye(cam, f, _turn + _lookYaw, _close, 1f);
                    Vector2 t = Target(f), e = new Vector2(eye.X, eye.Z), toPet = new Vector2(_focus.X, _focus.Z) - e, toSky = t - e;
                    float skyY = f.IsLantern ? f.Lantern.Y : foot + 8.4f, skyR = f.IsLantern ? 0.9f : 3.7f, d = Math.Max(1.5f, toSky.Length());
                    float low = Deg(Math.Atan2(f.Pet.Y + 0.02f - eye.Y, toPet.Length())) - 2f, high = Deg(Math.Atan2(skyY - eye.Y, d)) + Deg(Math.Atan2(skyR, Math.Sqrt(d * d + (skyY - eye.Y) * (skyY - eye.Y))));
                    float fov = Clamp(high - low, 42f, 74f), pitch = -Clamp(Math.Max(low + fov * 0.5f, high - fov * 0.5f), -6f, 44f);
                    float yaw = YawOf(Vector2.Normalize(Vector2.Normalize(toSky) * 1.6f + Vector2.Normalize(toPet)));   // trời ở giữa, bé lệch nhẹ
                    return Aim(eye, yaw, pitch - _lookPitch, fov, f.Aspect);
                }
                case ShowCam.Box:
                {
                    if (f.IsLantern) break;
                    Vector2 e = SkyStage.Spot - SkyStage.Away * 4.1f - SkyStage.Right * 1.3f, at = SkyStage.Spot + SkyStage.Right * 0.72f - SkyStage.Away * 0.5f;
                    SkyPose p = LookAt(new Vector3(e.X, _ground(e.X, e.Y) + 0.62f, e.Y), new Vector3(at.X, foot + 0.5f, at.Y), 50f);
                    return Aim(p.Eye, p.Yaw + _lookYaw * 0.5f, p.Pitch - _lookPitch, p.Fov, f.Aspect);
                }
                case ShowCam.High:
                {
                    Vector2 pet = new Vector2(_focus.X, _focus.Z);
                    Vector3 eye;
                    if (f.IsLantern)   // bay cạnh chiếc đèn nhìn xuống bé
                    {
                        Vector2 l = new Vector2(f.Lantern.X, f.Lantern.Z), off = l - pet + SkyStage.Away * 1.2f;
                        l += Vector2.Normalize(off) * 3f;
                        eye = new Vector3(l.X, Math.Max(f.Lantern.Y + 0.7f, foot + 3.2f), l.Y);
                        SkyPose up = LookAt(eye, f.Lantern + new Vector3(0f, 0.45f, 0f), 50f), down = LookAt(eye, f.Pet, 50f);
                        float fov = Clamp(down.Pitch - up.Pitch + 14f, 46f, 74f);
                        return Aim(eye, down.Yaw + _lookYaw * 0.4f, (up.Pitch + down.Pitch) * 0.5f - _lookPitch, fov, f.Aspect);
                    }
                    Vector2 h = SkyStage.Spot + SkyStage.Away * 14.5f;   // bên kia chỗ nổ nhìn lại: pháo bung ngay trước mặt, bé và cả khu vườn ở dưới
                    eye = new Vector3(h.X, foot + 10.2f, h.Y);
                    SkyPose top = LookAt(eye, new Vector3(h.X - SkyStage.Away.X, foot + 10.2f, h.Y - SkyStage.Away.Y), 50f), low = LookAt(eye, f.Pet, 50f);
                    float turn = low.Yaw - top.Yaw;
                    turn -= 360f * (float)Math.Round(turn / 360f);
                    float wide = Clamp(low.Pitch + 5f + 12f, 44f, 66f);
                    return Aim(eye, top.Yaw + turn * 0.7f + _lookYaw * 0.4f, low.Pitch + 5f - wide * 0.5f - _lookPitch, wide, f.Aspect);
                }
            }
            float g = _ground(SkyStage.Spot.X - SkyStage.Away.X * SkyStage.Back, SkyStage.Spot.Y - SkyStage.Away.Y * SkyStage.Back);
            SkyPose s = f.IsLantern ? SkyStage.LanternShot(f.T, g, f.Aspect) : SkyStage.Fireworks(g, f.Aspect);
            return new SkyPose(s.Eye, s.Yaw + _lookYaw * 0.5f, s.Pitch - _lookPitch, s.Fov);
        }

        // ------------------------------------------------------------------ hình học

        /// <summary>2 chỗ đứng ở 2 phía của bé: lia thẳng thì máy xuyên qua người bé, phải cắt cảnh.</summary>
        private static bool Across(Vector3 a, Vector3 b, Vector3 pet)
        {
            var p = new Vector2(a.X - pet.X, a.Z - pet.Z);
            var q = new Vector2(b.X - pet.X, b.Z - pet.Z);
            return Vector2.Dot(p, q) < 0.15f * p.Length() * q.Length();
        }

        /// <summary>Lia từ a sang b có quệt vào bé hay vào vật nào không.</summary>
        private bool Bumps(Vector3 a, Vector3 b, in ShowFrame f)
        {
            var p = new Vector2(a.X, a.Z);
            var q = new Vector2(b.X, b.Z);
            if (Gap(p, q, new Vector2(f.Pet.X, f.Pet.Z)) < 0.45f + 0.8f * f.PetTall) return true;
            float low = Math.Min(a.Y, b.Y) - f.Pet.Y;
            foreach (ShowBlocker k in _blockers)
                if (k.Tall > low && Gap(p, q, k.At) < k.Radius + 0.1f) return true;
            return false;
        }

        private static SkyPose LookAt(Vector3 eye, Vector3 at, float fov)
        {
            Vector3 d = at - eye;
            return new SkyPose(eye, Deg(Math.Atan2(d.X, d.Z)), -Deg(Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z))), fov);
        }

        private static SkyPose Aim(Vector3 eye, float yaw, float pitch, float fov, float aspect) => new SkyPose(eye, yaw, Clamp(pitch, -60f, 75f), SkyStage.FitFov(fov, aspect));

        private static SkyPose Mix(in SkyPose a, in SkyPose b, float k)
        {
            float turn = b.Yaw - a.Yaw;
            turn -= 360f * (float)Math.Round(turn / 360f);
            return new SkyPose(Vector3.Lerp(a.Eye, b.Eye, k), a.Yaw + turn * k, a.Pitch + (b.Pitch - a.Pitch) * k, a.Fov + (b.Fov - a.Fov) * k);
        }

        /// <summary>Điểm c cách đoạn a–b bao xa.</summary>
        private static float Gap(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 d = b - a;
            float u = Clamp(Vector2.Dot(c - a, d) / Math.Max(1e-5f, d.LengthSquared()), 0f, 1f);
            return Vector2.Distance(c, a + d * u);
        }

        private static Vector2 Dir(float yaw)
        {
            float a = yaw * (float)Math.PI / 180f;
            return new Vector2((float)Math.Sin(a), (float)Math.Cos(a));
        }

        private static Vector2 Turn(Vector2 d, float deg) => Dir(YawOf(d) + deg);

        private static float YawOf(Vector2 d) => Deg(Math.Atan2(d.X, d.Y));

        private static float Deg(double rad) => (float)(rad * 180.0 / Math.PI);

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
