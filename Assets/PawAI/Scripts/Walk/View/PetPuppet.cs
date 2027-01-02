using System;
using System.Collections.Generic;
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
    /// 1 bé ở chỗ đông bé (công viên G108, vườn có khách G116): thân <see cref="ParkBody"/> (C# thuần, nơi gọi cho chạy) → hình <see cref="PlayActor"/>. Lớp này xoay người, chọn dáng,
    /// nhìn ai, chào nhau khi lại gần.
    /// </summary>
    internal class PetPuppet
    {
        private const float HelloNear = 2.1f, HelloAgain = 30f;

        public ParkBody Body;
        public PlayActor View;

        private float _yaw, _pitch, _wasUp, _enjoy, _crouch, _still, _speed;
        private float _helloIn = 2.5f, _sitAfter = 9f;   // G111
        private bool _arrived;
        private readonly Dictionary<int, float> _met = new Dictionary<int, float>();   // vừa chào bé nào, lúc nào
        private NVec2 _was;

        /// <summary>Vừa dựng xong (hoặc vừa đổi hình): lấy chỗ đang đứng làm mốc.</summary>
        public void Ready()
        {
            if (View.Manner != null) _sitAfter = 9f / Mathf.Pow(View.Manner.Rest, 1.6f);   // bé lười đứng chút là ngồi, bé hiếu động đứng hoài
            _was = Body.Pos;
            _wasUp = Body.Up;
            _yaw = View.Root.eulerAngles.y;
            _speed = 0f;
        }

        /// <param name="at">Chỗ đứng trong cảnh (trên mặt đất).</param>
        /// <param name="look">Nhìn về đâu (null = nhìn tự nhiên).</param>
        public void Show(float dt, Vector3 at, Vector3? look)
        {
            ParkBody b = Body;
            PlayActor v = View;
            NVec2 f = b.Face - b.Pos;
            bool now = dt <= 0f;
            if (f.LengthSquared() > 1e-4f && !v.Floored)
            {
                float want = Mathf.Atan2(f.X, f.Y) * Mathf.Rad2Deg + (v.Turned ? 180f : 0f);
                _yaw = now ? want : Mathf.LerpAngle(_yaw, want, 1f - Mathf.Exp(-(b.Anim == ParkAnim.Run ? 12f : 8f) * dt));
            }
            // thang, máng trượt: thân nghiêng theo dốc
            float flat = NVec2.Distance(b.Pos, _was), rise = b.Up - _wasUp, tilt = 0f;
            if (b.Spot == (int)ParkSpotKind.Slide && flat > 1e-4f && b.Up > 0.05f) tilt = Mathf.Clamp(-Mathf.Atan2(rise, flat) * Mathf.Rad2Deg, -42f, 42f);
            _pitch = now ? 0f : Mathf.Lerp(_pitch, tilt, 1f - Mathf.Exp(-9f * dt));
            _was = b.Pos;
            _wasUp = b.Up;
            v.Root.SetPositionAndRotation(at + Vector3.up * b.Up + v.Nudge, Quaternion.Euler(_pitch, _yaw, 0f));
            float speed = now ? 0f : flat / dt;
            _speed = Mathf.Lerp(_speed, speed, now ? 1f : 1f - Mathf.Exp(-14f * dt));

            ParkAnim anim = b.Anim;
            bool walks = anim == ParkAnim.Walk || anim == ParkAnim.Run, moving = walks && _speed > 0.06f;
            _still = anim == ParkAnim.Stand && b.Meet == null && b.Spot < 0 ? _still + dt : 0f;
            v.Avatar.SetPose(anim == ParkAnim.Lie ? AvatarPose.Sleep : !moving ? AvatarPose.Idle : anim == ParkAnim.Run ? AvatarPose.Run : AvatarPose.Walk);
            v.Avatar.SetMoveSpeed(moving ? _speed : 0f);
            MeetPet meet = b.Meet != null && !b.Meet.Gathering ? b.Meet.PetOf(b) : null;
            bool lie = anim == ParkAnim.Lie;
            _enjoy = Mathf.MoveTowards(_enjoy, meet != null ? meet.Enjoy : 0f, dt * 3f);
            _crouch = Mathf.MoveTowards(_crouch, anim == ParkAnim.Crouch ? 0.75f : 0f, dt * 3f);
            if (moving) v.Hush();
            v.Avatar.SetPetted(Mathf.Max(_enjoy, v.Glad));
            v.Avatar.SetLook(v.Look(_enjoy, lie, moving));
            v.Avatar.LookAt(lie || _enjoy > 0.3f || v.Turned ? (Vector3?)null : look);
            if (v.Full != null)
            {
                if (moving && v.Floored) v.Full.GetUp();
                v.Full.SetProwl(_crouch);
                v.Full.SetHeld(sit: anim == ParkAnim.Sit || _still > _sitAfter && !v.Busy ? 1f : 0f, belly: anim == ParkAnim.Belly ? 1f : 0f);
            }
            v.Tick(dt);
            if (!moving && anim == ParkAnim.Stand && !v.Busy) v.Measure(1f - Mathf.Exp(-3f * dt));
        }

        /// <summary>Bé nhìn bé đang chơi cùng, không thì nhìn bé gần nhất đang ở trước mặt.</summary>
        /// <param name="owner">Máy quay, chỉ đưa vào cho bé nhà mình: bé quấn chủ hay ngoái nhìn bạn.</param>
        public Vector3? See(IEnumerable<PetPuppet> all, Func<ParkBody, PlayActor> viewOf, Camera owner)
        {
            if (Body.Meet != null) return viewOf(Body.Meet.A == Body ? Body.Meet.B : Body.Meet.A)?.Avatar.HeadTop;
            if (Body.Spot >= 0 || Body.Moving) return null;
            if (owner != null && View.Glancing) return owner.transform.position;
            PetPuppet best = null;
            float near = 5f;
            foreach (PetPuppet o in all)
            {
                if (o == this) continue;
                float d = NVec2.Distance(o.Body.Pos, Body.Pos);
                if (d >= near || d < 0.3f) continue;
                near = d;
                best = o;
            }
            return best?.View.Avatar.HeadTop;
        }

        /// <summary>
        /// G111: mới tới thì làm nết riêng "thấy bạn tới" (nếu có); đang đứng rảnh mà có bé lại gần thì mỗi bé đáp một kiểu: bé dạn nhảy mừng, bé nhát lùi lại,
        /// bé kiêu quay lưng liếm lông. Mỗi cặp nửa phút một lần. Chỉ là cử chỉ nhìn cho vui nên không gửi qua mạng.
        /// </summary>
        public void Hello<T>(Dictionary<int, T> all, float dt) where T : PetPuppet
        {
            bool free = Body.Meet == null && Body.Spot < 0 && !Body.Moving && Body.Anim == ParkAnim.Stand && !View.Busy && !View.Floored;
            if (!free) return;
            if ((_helloIn -= dt) > 0f) return;
            _helloIn = 0.3f;
            if (!_arrived)
            {
                _arrived = true;
                if (View.Quirk(RitualCue.Arrive)) return;
            }
            if (View.Manner == null) return;
            foreach (KeyValuePair<int, T> p in all)
            {
                T o = p.Value;
                if (o == this || o.Body.Meet != null || o.Body.Spot >= 0 || NVec2.Distance(o.Body.Pos, Body.Pos) > HelloNear) continue;
                if (_met.TryGetValue(p.Key, out float at) && Time.time < at + HelloAgain) continue;
                _met[p.Key] = Time.time;
                Body.TurnTo(o.Body.Pos);
                View.React();
                _helloIn = 1.5f;
                return;
            }
        }
    }
}
