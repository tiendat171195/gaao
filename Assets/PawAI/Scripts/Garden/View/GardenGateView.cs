using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Cổng vườn góc phải phía trước (G116): 2 cánh gỗ giữa 2 cột đèn. Mở: 2 cánh dang ra ngoài, bạn bè qua được. Đóng: khép lại, có then cài; khách được cho qua thì cổng hé ra
    /// cho bé đi rồi tự khép. Chạm cổng = App hỏi đóng / mở. Chỉ là hình: ai được qua do SocialService + máy chủ quyết.
    /// </summary>
    public sealed class GardenGateView : MonoBehaviour
    {
        /// <summary>Mở rộng hết / hé cho 1 bé qua (độ).</summary>
        private const float Wide = 104f, Ajar = 72f, Near = 1.7f;

        private Transform _front, _back, _latch;
        private float _angle, _speed, _latchT = 1f, _passT;
        private bool _open = true;

        /// <summary>Bạn chạm cổng.</summary>
        public Action Tapped { get; set; }

        /// <summary>Giữa khe cổng, trên mặt đất.</summary>
        public Vector3 Center { get; private set; }

        public bool Open => _open;

        public static GardenGateView Create(Transform parent)
        {
            var go = new GameObject("GardenGate");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<GardenGateView>();
            v.Build();
            return v;
        }

        private void Build()
        {
            const float x = GardenSpots.GateX;
            float mid = (GardenSpots.GateZ0 + GardenSpots.GateZ1) * 0.5f, half = (GardenSpots.GateZ1 - GardenSpots.GateZ0) * 0.5f - 0.12f;
            Center = new NVec2(x, mid).ToGarden();
            _front = Hinge("LeafFront", new NVec2(x, GardenSpots.GateZ0 + 0.11f));
            _back = Hinge("LeafBack", new NVec2(x, GardenSpots.GateZ1 - 0.11f));
            SceneryUnity.Spawn(StructureGen.GateLeaf(half, -1f, 3), _front, "Leaf");   // mặt đẹp của cả 2 cánh quay vào vườn
            SceneryUnity.Spawn(StructureGen.GateLeaf(half, 1f, 8), _back, "Leaf");
            _latch = Prim.Group(_front, "Latch", new Vector3(half - 0.2f, 0.74f, 0.075f));
            SceneryUnity.Spawn(StructureGen.GateLatch(5), _latch, "Bar");
            // chạm: 1 khối trùm khe cổng + 2 cột đèn, thêm 1 khối theo từng cánh
            Tap(transform, Center + new Vector3(0f, 0.85f, 0f), new Vector3(0.62f, 1.8f, half * 2f + 1f));
            Tap(_front, new Vector3(half * 0.5f, 0.6f, 0f), new Vector3(half, 1.2f, 1.3f));   // cánh gần máy quay nằm sau rào: khối chạm dày hẳn ra để nhận ngón tay trước cột + thanh rào
            Tap(_back, new Vector3(half * 0.5f, 0.6f, 0f), new Vector3(half, 1.2f, 0.3f));
            Set(true, true);
        }

        private Transform Hinge(string name, NVec2 at) => Prim.Group(transform, name, at.ToGarden());

        private void Tap(Transform owner, Vector3 center, Vector3 size)
        {
            Transform t = Prim.Group(owner, "Tap");
            t.gameObject.layer = GardenBuilder.TapOnlyLayer;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = center;
            box.size = size;
            var h = t.gameObject.AddComponent<TapHandle>();
            h.Still = true;
            h.Tapped = () => Tapped?.Invoke();
        }

        /// <summary>Đóng / mở. `now` = tới thẳng thế cuối, không diễn (vừa vào vườn).</summary>
        public void Set(bool open, bool now = false)
        {
            if (!now && open != _open)
            {
                Sfx.PlayVaried(SoundId.Creak, 0.4f);
                _passT = 0f;
            }
            _open = open;
            if (!now) return;
            _angle = open ? Wide : 0f;
            _speed = 0f;
            _latchT = open ? 1f : 0f;
            Pose();
        }

        /// <summary>1 bé đang ở `p`: gần cổng mà cổng đóng thì hé ra cho bé qua.</summary>
        public void Pass(Vector3 p)
        {
            float dx = p.x - Center.x, dz = p.z - Center.z;
            if (_open || dx * dx + dz * dz > Near * Near) return;
            if (_passT <= 0f && _angle < 5f) Sfx.PlayVaried(SoundId.Creak, 0.28f);
            _passT = 0.9f;
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            _passT = Mathf.Max(0f, _passT - dt);
            float want = _open ? Wide : _passT > 0f ? Ajar : 0f, was = _angle;
            bool still = Mathf.Abs(want - _angle) < 0.05f && Mathf.Abs(_speed) < 0.5f;
            float latch = !_open && _passT <= 0f && _angle < 1.5f ? 0f : 1f;
            if (still && Mathf.Approximately(latch, _latchT)) return;
            if (latch < 1f || _latchT > 0.95f)   // mở: nhấc then lên trước rồi cánh mới dang
            {
                _speed += ((want - _angle) * 26f - _speed * 7.5f) * dt;   // cánh gỗ nặng: đà qua một chút rồi dừng
                _angle += _speed * dt;
                if (_angle < 0f)   // 2 cánh chạm nhau: cộp
                {
                    _angle = 0f;
                    if (_speed < -25f) Sfx.PlayVaried(SoundId.StepWood, 0.45f);
                    _speed = Mathf.Abs(_speed) * 0.18f;
                }
            }
            if (was > 1.5f && _angle <= 1.5f && latch <= 0f) Sfx.PlayVaried(SoundId.StepWood, 0.3f);
            _latchT = Mathf.MoveTowards(_latchT, latch, dt * 4f);
            Pose();
        }

        private void Pose()
        {
            // trục +X của cánh: đóng = dọc khe cổng, mở = quay ra ngoài vườn (+X của cảnh)
            _front.localRotation = Quaternion.Euler(0f, -90f + _angle, 0f);
            _back.localRotation = Quaternion.Euler(0f, 90f - _angle, 0f);
            _latch.localRotation = Quaternion.Euler(0f, 0f, 82f * Mathf.SmoothStep(0f, 1f, _latchT));
        }
    }
}
