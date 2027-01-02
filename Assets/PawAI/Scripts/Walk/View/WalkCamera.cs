using System;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>Camera đang nhìn kiểu nào (đổi mượt giữa các kiểu).</summary>
    public enum WalkShot
    {
        /// <summary>Bé đang đi: theo góc bạn chọn (<see cref="WalkOrbit"/>).</summary>
        Follow,
        /// <summary>Bé đang ngắm 1 góc nhỏ: lệch sang bên thấy cả bé lẫn món đó.</summary>
        Spot,
        /// <summary>Ngã rẽ: lùi xa + cao hơn cho thấy cả 2 lối.</summary>
        Fork,
        /// <summary>Ngồi nghỉ: sau lưng bé, thấp và gần, nhìn ra xa cùng bé.</summary>
        Rest,
        /// <summary>Bé luồn lối cỏ rạp vào chốn nhỏ: bám sát, thấp, cỏ dạt 2 bên ống kính.</summary>
        Trail,
        /// <summary>Ở chốn nhỏ: rất thấp, chếch bên, lấy trọn cảnh phía trước bé.</summary>
        Nook,
    }

    /// <summary>
    /// Camera đi dạo (toạ độ trong cảnh). 25/12 (G79) làm lại: quay quanh BÉ theo góc bạn chọn và giữ nguyên góc đó suốt đường
    /// (trước đây buông tay 3 giây là tự về sau lưng, bé lại nhỏ xíu ở xa). 1 ngón kéo = xoay, ngước; 2 ngón chụm / xoè = xa gần; 6 góc sẵn.
    /// Để mặc định thì máy tự lia khi bé ngắm góc nhỏ, ngồi nghỉ. Ngã rẽ, lối cỏ, chốn nhỏ: máy luôn tự lùi cho thấy cảnh rồi trả lại góc của bạn
    /// (lúc đó kéo tay chỉ nhìn quanh tạm). Bé nhỏ thì máy lại gần, bé chạy thì máy nhả ra một chút.
    /// 2/1 (G110): góc mặc định lùi xa, hạ thấp, bé ở 1/3 dưới màn; máy trôi chậm về phía có cảnh đẹp (<see cref="Scenic"/>).
    /// Vướng thân cây, đá: máy vòng sang bên gần nhất còn thoáng, hết chỗ mới nhích lại gần. Không chui xuống đất.
    /// </summary>
    public sealed class WalkCamera
    {
        public const float Fov = 58f;

        /// <summary>Cỏ, hoa cách ống kính bấy nhiêu mét thì rẽ sang 2 bên (shader, _PawAINear.w): camera thấp mà không bị lá che mặt.</summary>
        public const float Part = 1.15f;

        /// <summary>Chiều cao đỉnh đầu (không kể tai) mà các góc máy được ngắm sẵn (m): mèo Teen.</summary>
        public const float RefHeight = 0.84f;

        private const float Lag = 0.62f;         // giây "trễ" theo hướng bé (càng lớn càng êm)
        private const float DodgeEvery = 0.2f;   // bao lâu dò chỗ vướng 1 lần
        private const float Grip = 11f;          // tâm quay bám bé chặt cỡ nào (1 / giây)
        private const float SwingDist = 3.5f;   // đứng cách bấy nhiêu mét thì nhìn ngang hông thấy trọn mèo Teen trên màn 9:19,5

        private readonly Func<float, float, float> _ground;
        private readonly Func<Vector2, bool> _blocked;
        private float _heading, _yaw, _dist = 2.4f, _height = 1.2f, _ahead = 0.4f, _lookUp = 0.6f, _size = 1f, _run;
        private float _lookYaw, _lookPitch, _lookZoom = 1f;   // kéo tay lúc máy đang tự lia: chỉ nhìn quanh tạm
        private float _dodge, _dodgeWant, _dodgeIn, _room = 99f, _quick, _lift, _settle, _clearFor;
        private float _drift, _vDrift, _vHeading, _vYaw, _vDist, _vHeight, _vUp, _vAhead, _vDodge, _swing, _vSwing;
        private bool _story;
        private Vector3 _pivot, _rel, _pos, _look;
        private Vector2 _late;

        /// <summary>Góc máy bạn chọn.</summary>
        public WalkOrbit Orbit { get; } = new WalkOrbit();

        /// <summary>Góc máy của chốn nhỏ bé đang ngồi (kiểu <see cref="WalkShot.Nook"/>).</summary>
        public NookFrame Nook { get; set; } = new NookFrame(3.1f, 0.9f, 16f, 0.55f, 0.9f);

        /// <summary>Cảnh đẹp nằm lệch hướng đi bao nhiêu độ (<see cref="WalkScenic.Yaw"/>): để góc mặc định thì máy nghiêng dần về phía đó. null = giữ góc sẵn.</summary>
        public float? Scenic { get; set; }

        /// <summary>Nghiêng về phía <see cref="Scenic"/> trong bao lâu (giây): ngắm cảnh thì trôi chậm, có bạn đang thò đầu ra thì nhanh hơn kẻo đi qua mất.</summary>
        public float ScenicTime { get; set; } = 2.6f;

        /// <summary>Bé cao bao nhiêu (m): bé nhỏ thì máy lại gần hơn.</summary>
        public float PetHeight { get; set; } = RefHeight;

        /// <summary>Bé đang đi nhanh bao nhiêu (m/s).</summary>
        public float PetSpeed { get; set; }

        /// <summary>Cỏ, hoa cách ống kính bấy nhiêu mét thì rẽ ra lúc này: máy càng lùi xa thì rẽ càng rộng, cỏ cao không che bé.</summary>
        public float PartNow => Mathf.Max(Part, 0.58f * (_dist + _swing));

        /// <summary>Máy đang tự quay theo cảnh (ngã rẽ, lối nhỏ, chốn nhỏ): góc bạn chọn chờ tới lúc bé đi tiếp.</summary>
        public bool Telling => _story;

        public Vector3 Position => _pos;
        public Vector3 LookPoint => _look;

        /// <summary>Hướng bé đang đi, đã làm êm (độ, 0 = +Z).</summary>
        public float Travel => _heading;

        /// <summary>Máy đang quay từ phía trước / bên hông: trái phải trên màn không còn khớp hướng đi.</summary>
        public bool Turned => Mathf.Abs(Mathf.DeltaAngle(0f, _yaw)) > 60f;

        public WalkCamera(Func<float, float, float> groundHeight, Func<Vector2, bool> blocked = null)
        {
            _ground = groundHeight;
            _blocked = blocked;
        }

        /// <summary>1 ngón kéo (pixel đã chia theo mật độ màn): ngang = xoay quanh bé, dọc = lên cao / xuống thấp.</summary>
        public void Drag(float dx, float dy)
        {
            if (_story)
            {
                _lookYaw = Mathf.Clamp(_lookYaw + dx * WalkOrbit.YawPerPx, -170f, 170f);
                _lookPitch = Mathf.Clamp(_lookPitch - dy * WalkOrbit.PitchPerPx, -14f, 40f);
            }
            else Orbit.Drag(dx, dy);
            _quick = 0.4f;
        }

        /// <summary>2 ngón chụm / xoè (hay lăn chuột): &gt; 1 = lại gần.</summary>
        public void Pinch(float ratio)
        {
            if (_story) _lookZoom = Mathf.Clamp(_lookZoom / Mathf.Max(0.01f, ratio), 0.55f, 1.8f);
            else Orbit.Pinch(ratio);
            _quick = 0.4f;
        }

        public void Snap(Vector3 pet, Vector2 facing)
        {
            _heading = Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg;
            Tick(pet, facing, WalkShot.Follow, pet, 0f);
        }

        /// <summary>Lùi được bao xa theo hướng này mà không đâm vào thân cây, đá (m).</summary>
        private float Room(Vector3 pet, float yawDeg, float dist)
        {
            if (_blocked == null) return dist;
            float yaw = yawDeg * Mathf.Deg2Rad, sx = Mathf.Sin(yaw), sz = Mathf.Cos(yaw);
            for (float d = 0.7f; d <= dist + 0.2f; d += 0.2f)
                if (_blocked(new Vector2(pet.x - sx * d, pet.z - sz * d))) return Mathf.Max(0.8f, d - 0.3f);
            return dist;
        }

        /// <summary>Chỗ đứng của máy có bị cây, đá chắn không: tìm góc lệch nhỏ nhất còn thoáng (nhìn trước hơn 1 giây đường bé đi).</summary>
        private void Dodge(Vector3 pet, Vector2 facing, float yaw, float dist, float dt)
        {
            _dodgeIn -= dt;
            if (_blocked == null || (_dodgeIn > 0f && dt > 0f)) return;
            _dodgeIn = DodgeEvery;
            var way = new Vector3(facing.x, 0f, facing.y) * PetSpeed;
            float Free(float off) => Mathf.Min(Room(pet, yaw + off, dist), Mathf.Min(Room(pet + way * 0.6f, yaw + off, dist), Room(pet + way * 1.3f, yaw + off, dist)));
            float need = dist * 0.85f, best = 0f, most = Free(0f);
            int wide = PetSpeed > 0.25f ? 5 : 11;   // bé đứng yên cạnh tảng đá to: cho vòng hẳn sang phía bên kia
            for (int i = 1; i <= wide && most < need; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float side = _dodgeWant < 0f ? s : -s;   // đang né bên nào thì ưu tiên bên đó, khỏi lắc qua lắc lại
                    float off = i * 15f * side, free = Free(off);
                    if (free <= most + 0.1f) continue;
                    most = free;
                    best = off;
                    if (most >= need) break;
                }
            // chỗ lệch ít hơn vừa thoáng: chờ thoáng hẳn một lúc rồi mới quay về, khỏi lắc theo từng gốc cây
            float keep = Free(_dodgeWant);
            if (Mathf.Abs(best) < Mathf.Abs(_dodgeWant) - 1f && keep >= need && (_clearFor += DodgeEvery) < 1f)
            {
                _room = keep;
                return;
            }
            _clearFor = 0f;
            _dodgeWant = best;
            _room = most;
        }

        /// <summary>Lò xo tắt dần tới hạn: khởi động êm, tới nơi êm, không vọt quá (đổi góc bằng "lerp mũ" thì khung đầu tiên máy giật mạnh).</summary>
        private static float Spring(float cur, float goal, ref float v, float time, float dt)
        {
            if (dt <= 0f)
            {
                v = 0f;
                return goal;
            }
            float w = 2f / Mathf.Max(0.02f, time), x = w * dt, e = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x), d = cur - goal, k = (v + w * d) * dt;
            v = (v - w * k) * e;
            return goal + (d + k) * e;
        }

        /// <summary>Như trên cho góc, không quay nhanh quá `most` độ / giây (bé quay ngoắt lại thì máy vẫn vòng từ tốn).</summary>
        private static float SpringAngle(float cur, float goal, ref float v, float time, float dt, float most)
        {
            float next = Spring(cur, cur + Mathf.DeltaAngle(cur, goal), ref v, time, dt), step = most * dt;
            if (dt <= 0f || Mathf.Abs(next - cur) <= step) return next;
            v = Mathf.Sign(next - cur) * most;
            return cur + Mathf.Sign(next - cur) * step;
        }

        /// <summary>Mỗi khung hình: `pet` = chân bé, `facing` = hướng bé (mặt đất), `focus` = chỗ bé đang để ý (cho kiểu Spot / Fork / Nook).</summary>
        public void Tick(Vector3 pet, Vector2 facing, WalkShot shot, Vector3 focus, float dt)
        {
            bool now = dt <= 0f;
            float K(float rate) => now ? 1f : 1f - Mathf.Exp(-dt * rate);
            bool story = shot == WalkShot.Fork || shot == WalkShot.Trail || shot == WalkShot.Nook || (Orbit.Auto && shot != WalkShot.Follow);
            if (story != _story)
            {
                _story = story;
                _settle = 1.6f;
                _lookYaw = _lookPitch = 0f;
                _lookZoom = 1f;
            }
            _quick = Mathf.Max(0f, _quick - dt);
            _settle = Mathf.Max(0f, _settle - dt);
            _size = Mathf.Lerp(_size, Mathf.Lerp(1f, Mathf.Clamp(PetHeight / RefHeight, 0.45f, 1.7f), 0.85f), K(0.9f));
            _run = Mathf.Lerp(_run, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 2.8f, PetSpeed)), K(1.2f));

            // hướng đi: trễ cho êm; máy tự lia thì quay theo món bé đang ngắm. Bé đứng yên ngoảnh qua lại thì góc của bạn không quay theo
            Vector2 dir = facing;
            if (story && (shot == WalkShot.Spot || shot == WalkShot.Nook))   // ngã rẽ: bé ngó qua ngó lại 2 lối, máy thì đứng yên nhìn cả hai
            {
                var f = new Vector2(focus.x - pet.x, focus.z - pet.z);
                if (f.sqrMagnitude > 0.04f) dir = f.normalized;
            }
            if (dir.sqrMagnitude > 1e-6f)
            {
                float want = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                float lag = story ? (shot == WalkShot.Trail ? Lag : 0.95f) : _settle > 0f ? 1f : PetSpeed < 0.25f ? 2.6f : Turned ? 0.95f : Lag;
                _heading = SpringAngle(_heading, want, ref _vHeading, lag, dt, 100f);
            }

            float yaw, dist, height, up, ahead;
            if (story)
            {
                up = 0.7f;
                switch (shot)
                {
                    case WalkShot.Fork: dist = 4.9f; height = 2.1f; yaw = 0f; ahead = 4f; break;
                    case WalkShot.Rest: dist = 3.2f; height = 1.25f; yaw = 16f; ahead = 5f; break;
                    case WalkShot.Trail: dist = 2.2f; height = 0.95f; yaw = 0f; ahead = 1.6f; break;
                    case WalkShot.Nook: dist = Nook.Dist; height = Nook.Height; yaw = Nook.Side; ahead = 1f; break;
                    default: dist = 3f; height = 1.15f; yaw = 34f; ahead = 0.5f; break;
                }
                dist *= _lookZoom * (shot == WalkShot.Nook || shot == WalkShot.Fork ? 1f : Mathf.Lerp(1f, _size, 0.6f));
                height += dist * Mathf.Tan(_lookPitch * Mathf.Deg2Rad);
                yaw += _lookYaw;
            }
            else
            {
                WalkFrame f = Orbit.Now;
                float away = f.Dist * _size * (1f + 0.16f * _run), p = f.Pitch * Mathf.Deg2Rad;
                dist = away * Mathf.Cos(p);
                up = f.Up * _size;
                height = up + away * Mathf.Sin(p);
                _drift = Scenic.HasValue ? Spring(_drift, Scenic.Value, ref _vDrift, ScenicTime, dt) : f.Yaw;   // trôi chậm: mắt kịp ngắm, không thấy máy đang quay
                yaw = Orbit.Auto ? _drift : f.Yaw;
                ahead = f.Lead * _size;
            }

            // đổi góc: kéo tay thì bám ngay, chọn góc sẵn / máy tự lia thì trôi êm; vòng nửa vòng quanh bé thì từ tốn hơn
            float turn = Mathf.Abs(Mathf.DeltaAngle(_yaw, yaw));
            float ease = _quick > 0f ? 0.07f : (story ? (shot == WalkShot.Nook ? 1.3f : 0.85f) : _settle > 0f ? 0.95f : 0.5f) + 0.45f * Mathf.Clamp01(turn / 160f);
            Dodge(pet, facing, _heading + yaw, dist, dt);
            _dodge = Spring(_dodge, _dodgeWant, ref _vDodge, 0.6f, dt);
            _dist = Spring(_dist, Mathf.Min(dist, _room), ref _vDist, ease, dt);
            _yaw = SpringAngle(_yaw, yaw, ref _vYaw, ease, dt, _quick > 0f ? 1500f : 130f);
            _height = Spring(_height, height, ref _vHeight, ease, dt);
            _lookUp = Spring(_lookUp, up, ref _vUp, ease, dt);
            _ahead = Spring(_ahead, ahead, ref _vAhead, ease, dt);

            // đang vòng ngang hông bé ở cự ly gần: lùi ra đủ thấy trọn thân, qua hông rồi mới lại gần (bạn tự kéo tay thì giữ đúng cự ly bạn chọn)
            float flank = Mathf.Abs(Mathf.Sin(_yaw * Mathf.Deg2Rad)), wide = 0f;
            if (!story && _quick <= 0f && turn > 6f)
            {
                float roomy = SwingDist * _size * (1f + 0.16f * _run);
                wide = Mathf.Max(0f, Mathf.Min(roomy, Room(pet, _heading + _yaw + _dodge, roomy)) - _dist) * Mathf.Clamp01(turn / 30f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.85f, flank));
            }
            _swing = Spring(_swing, wide, ref _vSwing, 0.16f, dt);
            float far = _dist + _swing;

            // tâm quay bám sát bé (đất nhấp nhô thì êm hơn): bé luôn ở đúng 1 chỗ trên màn, đi nhanh hay chậm (bù quãng trễ: chạy 2,8 m/s là trễ 25 cm)
            float px = K(Grip), py = K(5f);
            _late = now ? Vector2.zero : Vector2.Lerp(_late, facing * (PetSpeed / Grip), K(5f));   // êm: bé rẽ góc thì máy không khựng
            _pivot = new Vector3(Mathf.Lerp(_pivot.x, pet.x + _late.x, px), Mathf.Lerp(_pivot.y, pet.y, py), Mathf.Lerp(_pivot.z, pet.z + _late.y, px));
            float a = (_heading + _yaw + _dodge) * Mathf.Deg2Rad;
            Vector3 at = _pivot + new Vector3(-Mathf.Sin(a) * far, _height, -Mathf.Cos(a) * far);
            // không chui xuống đất, đất nhô giữa đường không che bé
            float clear = story ? 0.55f : Mathf.Min(0.4f, 0.22f + 0.1f * far), lift = 0f;
            lift = Mathf.Max(lift, _ground(at.x, at.z) + clear - at.y);
            for (int i = 1; i <= 2; i++)
            {
                float t = i / 3f;
                Vector3 mid = Vector3.Lerp(_pivot + Vector3.up * (0.6f * _lookUp), at, t);
                lift = Mathf.Max(lift, (_ground(mid.x, mid.z) + 0.12f - mid.y) / t);
            }
            _lift = lift > _lift ? Mathf.Lerp(_lift, lift, K(9f)) : Mathf.Lerp(_lift, lift, K(2f));
            at.y = Mathf.Max(at.y + _lift, _ground(at.x, at.z) + 0.18f);

            float h = (_heading + (story ? _lookYaw * 0.35f : 0f)) * Mathf.Deg2Rad;
            // "đón trước" đẩy bé lệch ngang trên màn: chỉ cho lệch cỡ 20 cm, đúng ngang hông thì không đón chút nào
            float lead = story ? _ahead : Mathf.Min(_ahead, 0.2f * _size * (1f - flank * flank * flank * flank) / Mathf.Max(0.05f, flank));
            Vector3 rel = Vector3.up * _lookUp + new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h)) * lead;
            if (story && shot == WalkShot.Spot) rel = Vector3.Lerp(Vector3.up * 0.8f, focus + Vector3.up * 0.6f - _pivot, 0.34f);
            else if (shot == WalkShot.Nook) rel = Vector3.Lerp(Vector3.up * 0.6f, focus + Vector3.up * Nook.Up - _pivot, Nook.Blend);
            _rel = Vector3.Lerp(_rel, rel, K(_quick > 0f || (!story && _settle <= 0f && turn > 6f) ? 14f : 5f));
            _pos = at;
            _look = _pivot + _rel;
        }
    }
}
