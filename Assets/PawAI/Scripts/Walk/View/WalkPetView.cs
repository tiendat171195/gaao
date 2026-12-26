using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Bé khi đi dạo: hình thú của người chơi (DNA + dáng tiến hóa + phụ kiện) bước theo <see cref="WalkRunner"/> (C# thuần) trên mặt đất,
    /// mặt cầu, mặt đá bước. Thân quay theo hướng đi (mượt), đầu nhìn theo chỗ bé đang để ý. Ngồi nghỉ thì nhảy lên ghế; được vuốt ve thì lim dim.
    /// </summary>
    public sealed class WalkPetView : MonoBehaviour
    {
        private IPetAvatar _avatar;
        private PetMoodFx _fx;
        private Transform _host;
        private Vector3 _pos;
        private float _yaw, _petted, _rideK;
        private bool _seated, _airborne;
        private float _rideTime = 0.6f, _aim, _rise, _side = 1f;
        private Vector3? _ride;
        private Vector3 _rideAt, _rideGround;
        private Vector3? _plank;
        private Quaternion _rideFacing = Quaternion.identity;

        public IPetAvatar Avatar => _avatar;
        public PetMoodFx Fx => _fx;

        /// <summary>Chân bé (toạ độ thế giới).</summary>
        public Vector3 Feet => transform.position;

        /// <summary>Chỗ đứng trên đất, toạ độ trong cảnh (camera bám theo đây: bé đu xích đu thì máy quay không đu theo).</summary>
        public Vector3 Stand => _rideK > 0f ? Vector3.Lerp(_pos, _rideGround, Mathf.SmoothStep(0f, 1f, _rideK)) : _pos;

        /// <summary>Khổ người bé lúc ngồi: xích đu, ghế lấy số này để bé ngồi vừa.</summary>
        public SitBox SitSize => _avatar is SpeciesAvatar a ? a.SitSize : SitBox.Default;

        /// <summary>Giữa thân (chạm vào bé, camera nhìn vào đây).</summary>
        public Vector3 Center => transform.position + Vector3.up * 0.45f;

        /// <summary>Bé đang đi nhanh bao nhiêu (m/s), đã làm êm: camera nhả xa ra khi bé chạy.</summary>
        public float Speed { get; private set; }

        /// <summary>Bé cao bao nhiêu (m, từ chân tới đỉnh đầu, đã làm êm): camera lại gần hơn với bé nhỏ.</summary>
        public float Height { get; private set; } = WalkCamera.RefHeight;

        /// <summary>Hướng thân bé (thế giới): kỷ vật ngậm ở miệng quay theo.</summary>
        public Quaternion Facing => _host != null ? _host.rotation : transform.rotation;

        /// <summary>Chỗ bé nhìn chăm chú (thế giới) khi đang có khoảnh khắc: con bướm, bạn vịt, sao băng... null = nhìn theo đường đi.</summary>
        public Vector3? LookOverride { get; set; }

        /// <summary>Ngồi gọn 0..1 (nghỉ trên ghế, ngắm cảnh ở chốn nhỏ).</summary>
        public float Sit { get; set; }

        /// <summary>Lim dim 0..1 không cần tay vuốt (thở cùng bạn, ước trước đèn).</summary>
        public float Soothe { get; set; }

        /// <summary>
        /// Ngồi lên món đang cử động (ván xích đu): chân đặt ở `at`, thân quay theo `facing`, `ground` = mặt đất bên dưới (toạ độ trong cảnh),
        /// `plank` = khổ ván (xem SpeciesAvatar.Plank). null = nhảy xuống đất.
        /// </summary>
        public void Ride(Vector3? at, Quaternion facing, Vector3 ground = default, Vector3? plank = null)
        {
            if (plank.HasValue) _plank = plank;
            _ride = at;
            if (!at.HasValue) return;
            _rideAt = at.Value;
            _rideFacing = facing;
            _rideGround = ground;
        }

        /// <summary>
        /// Lên / xuống ghế, xích đu (26/12): quay mặt về phía ghế rồi bật nhảy thành 1 vòng cung cao hơn mép ghế, không chui từ dưới hay từ sau lưng ghế lên.
        /// </summary>
        private void Mount(bool up, float dt)
        {
            Vector3 way = _rideAt - _pos;
            float flat = new Vector2(way.x, way.z).magnitude;
            if (up && _rideK <= 0f)
            {
                _aim += dt;
                float off = Mathf.Abs(Mathf.DeltaAngle(_yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg));
                if (flat > 0.3f && off > 20f && _aim < 0.7f) return;   // còn đang quay lại phía ghế
            }
            else _aim = 0f;
            _rise = !up && _rideK >= 1f && _seated ? _rise + dt : 0f;
            if (_rise > 0f && _rise < SeatFit.RiseTime) return;   // đứng dậy trên ghế đã rồi mới nhảy xuống
            if ((up && _rideK <= 0f) || (!up && _rideK >= 1f))
            {
                _rideTime = Mathf.Clamp(0.4f + 0.16f * flat, 0.42f, 0.7f);
                (_avatar as SpeciesAvatar)?.PlayLeap(_rideTime);
            }
            _rideK = Mathf.MoveTowards(_rideK, up ? 1f : 0f, dt / _rideTime);
        }

        /// <summary>Tiếng bước chân của bé (cảnh báo mặt đất đang giẫm + trời mưa).</summary>
        public PetBodyAudio Steps { get; private set; }

        public static WalkPetView Create(Transform parent, PetService pets, EvolutionService evo)
        {
            var go = new GameObject("WalkPet");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<WalkPetView>();
            var host = new GameObject("Pet");
            host.transform.SetParent(go.transform, false);
            v._host = host.transform;
            v._avatar = PetAvatarFactory.Create(host, pets.Current.Dna, PetController.UsePlaceholder);
            if (evo != null) v._avatar.SetGrowth(evo.Look);
            AccessoryView.Attach(v._avatar, pets.Cosmetics?.Equipped ?? AccessoryKind.None);
            v._fx = host.AddComponent<PetMoodFx>();
            v._fx.Init(v._avatar);
            v.Steps = PetBodyAudio.Attach(host, v._avatar, null, 1.1f);
            v.Steps.Muted = () => v._rideK >= 1f;   // đang ngồi trên ghế / xích đu: chân không chạm đất (lúc bật nhảy, tiếp đất vẫn có tiếng)
            return v;
        }

        /// <summary>Nhịp mà bé đang đi (không phải dừng chơi, ngồi nghỉ).</summary>
        public static bool Roams(WalkPhase p) =>
            p == WalkPhase.Walking || p == WalkPhase.Approach || p == WalkPhase.Return || p == WalkPhase.TrailIn || p == WalkPhase.TrailOut;

        /// <summary>Đang nằm lăn hay đang bò dậy: cảnh chờ bé đứng lên đã.</summary>
        public bool Floored => _avatar is SpeciesAvatar a && a.Floored;

        public void GetUp()
        {
            if (_avatar is SpeciesAvatar a) a.GetUp();
        }

        /// <summary>Đặt ngay vào chỗ (lúc vào cảnh).</summary>
        public void Snap(WalkRunner r)
        {
            _pos = Ground(r.Map, r.Pos);
            _yaw = Yaw(r.Facing);
            transform.localPosition = _pos;
            _host.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            float tall = _avatar.HeadTop.y - transform.position.y;
            if (tall > 0.12f && tall < 2f) Height = tall;
        }

        /// <summary>
        /// Mỗi khung hình: bước theo vị trí của bé, quay thân, đầu nhìn chỗ bé để ý. `bench` = ghế bé đang ngồi nghỉ (null = không ngồi).
        /// </summary>
        public void Tick(WalkRunner r, WalkSeat? bench, float dt)
        {
            Vector3 want = Ground(r.Map, r.Pos);
            Vector3 prev = _pos;
            _pos = Vector3.Lerp(_pos, want, 1f - Mathf.Exp(-dt * 18f));
            transform.localPosition = _pos;
            Vector3 step = _pos - prev;
            step.y = 0f;
            float v = dt > 0f ? step.magnitude / dt : 0f;

            bool sit = bench.HasValue && r.Phase == WalkPhase.Resting, swing = _ride.HasValue && !sit;
            if (sit) SitOn(r.Map, bench.Value);
            _seated = sit || (_seated && _rideK > 0f && !swing);
            bool up = sit || swing;
            Vector3 toSeat = _rideAt - _pos;
            float wantYaw = up && _rideK < 1f && toSeat.x * toSeat.x + toSeat.z * toSeat.z > 0.09f ? Mathf.Atan2(toSeat.x, toSeat.z) * Mathf.Rad2Deg : Yaw(r.Facing);
            _yaw = Mathf.LerpAngle(_yaw, wantYaw, 1f - Mathf.Exp(-dt * (up ? 9f : 7f)));
            _host.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            Mount(up, dt);
            _airborne = _rideK > 0f && _rideK < 1f;
            MotionSolids.Quiet = _airborne || (_rideK > 0f && !_seated);   // ngồi yên trên ghế: thân, đuôi vẫn né lưng ghế
            if (_rideK > 0f)
            {
                float k = _rideK;
                Vector3 at = Vector3.Lerp(_pos, _rideAt, k);
                at.y = _pos.y + SeatFit.Hop(k, _rideAt.y - _pos.y);
                transform.localPosition = at;
                _host.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, _yaw, 0f), _rideFacing, SeatFit.Swivel(k));
            }

            bool moving = Roams(r.Phase) && !Floored;
            float speed = moving && !r.Held && _rideK <= 0.05f ? Mathf.Max(v, r.Speed * 0.9f) : 0f;
            Speed = Mathf.Lerp(Speed, speed, 1f - Mathf.Exp(-dt * 6f));
            float tall = _avatar.HeadTop.y - transform.position.y;
            if (_rideK <= 0f && tall > 0.12f && tall < 2f) Height = Mathf.Lerp(Height, tall, 1f - Mathf.Exp(-dt * 0.8f));
            _avatar.SetMoveSpeed(speed);
            _avatar.SetPose(speed > 2.4f ? AvatarPose.Run : speed > 0.12f ? AvatarPose.Walk : AvatarPose.Idle);

            // đầu nhìn chỗ bé để ý (đang đi: nhìn phía trước; ngắm góc nhỏ / ngã rẽ: nhìn món đó)
            NVec2 la = r.LookAt;
            float ly = r.Map.FootY(la.X, la.Y) + 0.35f;
            Transform root = transform.parent;
            _avatar.LookAt(LookOverride ?? (root != null ? root.TransformPoint(new Vector3(la.X, ly, la.Y)) : new Vector3(la.X, ly, la.Y)));

            if (_avatar is SpeciesAvatar own)
            {
                own.SetHeld(speed > 0.12f || _airborne ? 0f : Mathf.Max(Sit, sit ? 1f : 0f));
                own.Plank = _rideK > 0.6f && !_seated ? _plank : (Vector3?)null;
            }
            _petted = Mathf.MoveTowards(_petted, r.Held ? 1f : 0.7f * Soothe, dt * (r.Held ? 3f : 1.2f));
            _avatar.SetPetted(_petted);
        }

        /// <summary>Xếp bé vào ghế cho vừa khổ người: bé dài hơn mặt ghế thì ngồi dọc theo ghế, mặt ngoái ra cảnh; lưng luôn cách lưng ghế.</summary>
        private void SitOn(WalkMap m, WalkSeat s)
        {
            if (_rideK <= 0f && _aim <= 0f) _side = WalkBench.Local(s.Spot, new NVec2(_pos.x, _pos.z)).X > 0f ? -1f : 1f;
            NVec2 at = WalkBench.Sit(s.Spot, SitSize, s.Back, s.Front, _side, out float yaw);
            _rideAt = new Vector3(at.X, s.Y, at.Y);
            _rideFacing = Quaternion.Euler(0f, yaw, 0f);
            _rideGround = Ground(m, s.Spot.At);
        }

        private static Vector3 Ground(WalkMap m, NVec2 p) => new Vector3(p.X, m.FootY(p.X, p.Y), p.Y);

        private static float Yaw(NVec2 f) => f.LengthSquared() > 1e-6f ? Mathf.Atan2(f.X, f.Y) * Mathf.Rad2Deg : 0f;
    }
}
