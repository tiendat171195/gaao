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
        private float _yaw, _petted;
        private bool _perched;

        public IPetAvatar Avatar => _avatar;
        public PetMoodFx Fx => _fx;

        /// <summary>Chân bé (toạ độ thế giới).</summary>
        public Vector3 Feet => transform.position;

        /// <summary>Giữa thân (chạm vào bé, camera nhìn vào đây).</summary>
        public Vector3 Center => transform.position + Vector3.up * 0.45f;

        /// <summary>Hướng thân bé (thế giới): kỷ vật ngậm ở miệng quay theo.</summary>
        public Quaternion Facing => _host != null ? _host.rotation : transform.rotation;

        /// <summary>Chỗ bé nhìn chăm chú (thế giới) khi đang có khoảnh khắc: con bướm, bạn vịt, sao băng... null = nhìn theo đường đi.</summary>
        public Vector3? LookOverride { get; set; }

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
            return v;
        }

        /// <summary>Đặt ngay vào chỗ (lúc vào cảnh).</summary>
        public void Snap(WalkRunner r)
        {
            _pos = Ground(r.Map, r.Pos);
            _yaw = Yaw(r.Facing);
            transform.localPosition = _pos;
            _host.localRotation = Quaternion.Euler(0f, _yaw, 0f);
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

            bool moving = r.Phase == WalkPhase.Walking || r.Phase == WalkPhase.Approach || r.Phase == WalkPhase.Return;
            float speed = moving && !r.Held ? Mathf.Max(v, r.Speed * 0.9f) : 0f;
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

            _petted = Mathf.MoveTowards(_petted, r.Held ? 1f : 0f, dt * 3f);
            _avatar.SetPetted(_petted);
        }

        private static Vector3 Ground(WalkMap m, NVec2 p) => new Vector3(p.X, m.FootY(p.X, p.Y), p.Y);

        private static float Yaw(NVec2 f) => f.LengthSquared() > 1e-6f ? Mathf.Atan2(f.X, f.Y) * Mathf.Rad2Deg : 0f;
    }
}
