using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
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
        private bool _perched;
        private Vector3? _ride;
        private Vector3 _rideAt;
        private Quaternion _rideFacing = Quaternion.identity;

        public IPetAvatar Avatar => _avatar;
        public PetMoodFx Fx => _fx;

        /// <summary>Chân bé (toạ độ thế giới).</summary>
        public Vector3 Feet => transform.position;

        /// <summary>Chỗ đứng trên đất, toạ độ trong cảnh (camera bám theo đây: bé đu xích đu thì máy quay không đu theo).</summary>
        public Vector3 Stand => _pos;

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

        /// <summary>Cưỡi món đang cử động (ván xích đu): chân đặt ở `at`, thân quay theo `facing` (toạ độ trong cảnh). null = nhảy xuống đất.</summary>
        public void Ride(Vector3? at, Quaternion facing)
        {
            _ride = at;
            if (!at.HasValue) return;
            _rideAt = at.Value;
            _rideFacing = facing;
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
            v.Steps.Muted = () => v._rideK > 0.02f;   // đang đu xích đu: chân không chạm đất
            return v;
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
        /// Mỗi khung hình: bước theo vị trí của bé, quay thân, đầu nhìn chỗ bé để ý. `seatTop` = mặt ghế (toạ độ trong cảnh) khi bé đang ngồi nghỉ.
        /// </summary>
        public void Tick(WalkRunner r, Vector3? seatTop, float dt)
        {
            Vector3 want = Ground(r.Map, r.Pos);
            Vector3 prev = _pos;
            _pos = Vector3.Lerp(_pos, want, 1f - Mathf.Exp(-dt * 18f));
            transform.localPosition = _pos;
            Vector3 step = _pos - prev;
            step.y = 0f;
            float v = dt > 0f ? step.magnitude / dt : 0f;

            float wantYaw = Yaw(r.Facing);
            _yaw = Mathf.LerpAngle(_yaw, wantYaw, 1f - Mathf.Exp(-dt * 7f));
            _host.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            _rideK = Mathf.MoveTowards(_rideK, _ride.HasValue ? 1f : 0f, dt / 0.6f);
            MotionSolids.Quiet = _rideK > 0f;
            if (_rideK > 0f)   // nhảy lên / nhảy xuống thành 1 vòng cung nhỏ
            {
                float k = Mathf.SmoothStep(0f, 1f, _rideK);
                transform.localPosition = Vector3.Lerp(_pos, _rideAt, k) + Vector3.up * (0.24f * Mathf.Sin(Mathf.PI * _rideK));
                _host.localRotation = Quaternion.Slerp(Quaternion.Euler(0f, _yaw, 0f), _rideFacing, k);
            }

            bool moving = r.Phase == WalkPhase.Walking || r.Phase == WalkPhase.Approach || r.Phase == WalkPhase.Return || r.Phase == WalkPhase.TrailIn || r.Phase == WalkPhase.TrailOut;
            float speed = moving && !r.Held ? Mathf.Max(v, r.Speed * 0.9f) : 0f;
            Speed = Mathf.Lerp(Speed, speed, 1f - Mathf.Exp(-dt * 6f));
            float tall = _avatar.HeadTop.y - transform.position.y;
            if (_rideK <= 0f && !_perched && tall > 0.12f && tall < 2f) Height = Mathf.Lerp(Height, tall, 1f - Mathf.Exp(-dt * 0.8f));
            _avatar.SetMoveSpeed(speed);
            _avatar.SetPose(speed > 2.4f ? AvatarPose.Run : speed > 0.12f ? AvatarPose.Walk : AvatarPose.Idle);

            // đầu nhìn chỗ bé để ý (đang đi: nhìn phía trước; ngắm góc nhỏ / ngã rẽ: nhìn món đó)
            NVec2 la = r.LookAt;
            float ly = r.Map.FootY(la.X, la.Y) + 0.35f;
            Transform root = transform.parent;
            _avatar.LookAt(LookOverride ?? (root != null ? root.TransformPoint(new Vector3(la.X, ly, la.Y)) : new Vector3(la.X, ly, la.Y)));

            // ngồi ghế: nhảy lên mặt ghế (dời theo trục của thú)
            bool perch = r.Phase == WalkPhase.Resting && seatTop.HasValue;
            if (perch != _perched)
            {
                _perched = perch;
                if (perch)
                {
                    Vector3 off = seatTop.Value - want;
                    _avatar.SetPerch(Quaternion.Inverse(_host.localRotation) * off);
                }
                else _avatar.SetPerch(Vector3.zero);
            }

            if (_avatar is SpeciesAvatar own) own.SetHeld(speed > 0.12f ? 0f : Mathf.Max(Sit, perch ? 1f : 0f));
            _petted = Mathf.MoveTowards(_petted, r.Held ? 1f : 0.7f * Soothe, dt * (r.Held ? 3f : 1.2f));
            _avatar.SetPetted(_petted);
        }

        private static Vector3 Ground(WalkMap m, NVec2 p) => new Vector3(p.X, m.FootY(p.X, p.Y), p.Y);

        private static float Yaw(NVec2 f) => f.LengthSquared() > 1e-6f ? Mathf.Atan2(f.X, f.Y) * Mathf.Rad2Deg : 0f;
    }
}
