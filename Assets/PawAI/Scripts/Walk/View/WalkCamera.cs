using System;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>Camera đang nhìn kiểu nào (đổi mượt giữa các kiểu).</summary>
    public enum WalkShot
    {
        /// <summary>Sau lưng bé, hơi cao, nhìn đường phía trước.</summary>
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
    /// Camera đi dạo (toạ độ trong cảnh): đi theo sau lưng bé, trễ ~0,6 giây cho êm (bé lượn nhẹ trên đường mà camera không lắc).
    /// Người chơi kéo ngang để nhìn quanh; buông tay 3 giây thì camera tự về sau lưng bé. Không chui xuống đất.
    /// 23/12: hạ xuống ngang tầm bé (cao 1,25 m, trước 1,9 m nhìn chúi xuống chỉ thấy đất) nên hoa cỏ 2 bên cao quá mắt, tán cây che trên đầu;
    /// vướng thân cây, đá phía sau thì camera nhích lại gần bé.
    /// </summary>
    public sealed class WalkCamera
    {
        public const float Fov = 58f;

        /// <summary>Cỏ, hoa cách ống kính bấy nhiêu mét thì rẽ sang 2 bên (shader, _PawAINear.w): camera thấp mà không bị lá che mặt.</summary>
        public const float Part = 1.15f;

        private const float Lag = 1.7f;      // độ "trễ" theo hướng bé (càng nhỏ càng êm)
        private const float BackAfter = 3f;  // buông tay bao lâu thì về sau lưng

        private readonly Func<float, float, float> _ground;
        private readonly Func<Vector2, bool> _blocked;
        private float _heading, _yawOffset, _pitchOffset, _idle = 99f;
        private float _dist = 3f, _height = 1.25f, _side, _ahead = 2.2f, _lookUp = 0.7f;
        private Vector3 _pos, _look;
        private bool _snapped;

        /// <summary>Góc máy của chốn nhỏ bé đang ngồi (kiểu <see cref="WalkShot.Nook"/>).</summary>
        public NookFrame Nook { get; set; } = new NookFrame(3.1f, 0.9f, 16f, 0.55f, 0.9f);

        public Vector3 Position => _pos;
        public Vector3 LookPoint => _look;

        /// <summary>Hướng camera đang nhìn (độ, 0 = +Z).</summary>
        public float Heading => _heading + _yawOffset;

        public WalkCamera(Func<float, float, float> groundHeight, Func<Vector2, bool> blocked = null)
        {
            _ground = groundHeight;
            _blocked = blocked;
        }

        /// <summary>Người chơi kéo (pixel đã chia theo mật độ màn): ngang = xoay quanh bé, dọc = cao / thấp một chút.</summary>
        public void Drag(float dx, float dy)
        {
            _yawOffset = Mathf.Clamp(_yawOffset + dx * 0.32f, -170f, 170f);
            _pitchOffset = Mathf.Clamp(_pitchOffset - dy * 0.006f, -0.6f, 1.4f);
            _idle = 0f;
        }

        public void Snap(Vector3 pet, Vector2 facing)
        {
            _heading = Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg;
            _snapped = false;
            Tick(pet, facing, WalkShot.Follow, pet, 0f);
        }

        /// <summary>Lùi được bao xa sau lưng bé mà không đâm vào thân cây, đá (m).</summary>
        private float Room(Vector3 pet, float yawDeg, float dist)
        {
            if (_blocked == null) return dist;
            float yaw = yawDeg * Mathf.Deg2Rad;
            for (float d = 1.2f; d <= dist + 0.2f; d += 0.2f)
                if (_blocked(new Vector2(pet.x - Mathf.Sin(yaw) * d, pet.z - Mathf.Cos(yaw) * d))) return Mathf.Max(1.2f, d - 0.3f);
            return dist;
        }

        /// <summary>Mỗi khung hình: `pet` = chân bé, `facing` = hướng bé (mặt đất), `focus` = chỗ bé đang để ý (cho kiểu Spot / Fork).</summary>
        public void Tick(Vector3 pet, Vector2 facing, WalkShot shot, Vector3 focus, float dt)
        {
            _idle += dt;
            if (_idle > BackAfter)
            {
                float k = 1f - Mathf.Exp(-dt * 1.2f);
                _yawOffset = Mathf.Lerp(_yawOffset, 0f, k);
                _pitchOffset = Mathf.Lerp(_pitchOffset, 0f, k);
            }

            // hướng sau lưng: theo hướng bé, trễ cho êm; ngắm góc nhỏ thì nhìn theo hướng từ bé tới món đó
            Vector2 dir = facing;
            if (shot == WalkShot.Spot || shot == WalkShot.Fork || shot == WalkShot.Nook)
            {
                var f = new Vector2(focus.x - pet.x, focus.z - pet.z);
                if (f.sqrMagnitude > 0.04f) dir = f.normalized;
            }
            if (dir.sqrMagnitude > 1e-6f)
            {
                float want = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                _heading = dt <= 0f ? want : Mathf.LerpAngle(_heading, want, 1f - Mathf.Exp(-dt * (shot == WalkShot.Follow ? Lag : 1.1f)));
            }

            float dist, height, side, ahead, up = 0.7f;
            switch (shot)
            {
                case WalkShot.Spot: dist = 2.7f; height = 1.05f; side = 30f; ahead = 0.6f; break;
                case WalkShot.Fork: dist = 4.4f; height = 2.2f; side = 0f; ahead = 4f; break;
                case WalkShot.Rest: dist = 2.6f; height = 1.2f; side = 0f; ahead = 6f; break;
                case WalkShot.Trail: dist = 2.4f; height = 0.95f; side = 0f; ahead = 2f; break;
                case WalkShot.Nook: dist = Nook.Dist; height = Nook.Height; side = Nook.Side; ahead = 1f; break;
                default: dist = 3f; height = 1.25f; side = 0f; ahead = 2.2f; break;
            }
            float m = dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * (shot == WalkShot.Nook ? 0.7f : 1.4f));   // chốn nhỏ: hé cảnh thật chậm
            float room = Room(pet, _heading + _yawOffset + _side, dist);
            _dist = Mathf.Lerp(_dist, room, dt <= 0f ? 1f : room < _dist ? 1f - Mathf.Exp(-dt * 5f) : m);
            _lookUp = Mathf.Lerp(_lookUp, up, m);
            _height = Mathf.Lerp(_height, height + _pitchOffset, m);
            _side = Mathf.Lerp(_side, side, m);
            _ahead = Mathf.Lerp(_ahead, ahead, m);

            float yaw = (_heading + _yawOffset + _side) * Mathf.Deg2Rad;
            var back = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
            Vector3 want3 = pet + back * _dist + Vector3.up * _height;
            // không chui xuống đất (dốc sau lưng bé) — nhấc lên cả điểm giữa
            float g = _ground(want3.x, want3.z) + 0.55f;
            Vector3 mid = (pet + want3) * 0.5f;
            float gm = _ground(mid.x, mid.z) + 0.4f;
            want3.y = Mathf.Max(want3.y, g, want3.y + (gm - mid.y));

            float hy = (_heading + _yawOffset * 0.35f) * Mathf.Deg2Rad;
            var fwd = new Vector3(Mathf.Sin(hy), 0f, Mathf.Cos(hy));
            Vector3 look = pet + Vector3.up * _lookUp + fwd * _ahead;
            if (shot == WalkShot.Spot) look = Vector3.Lerp(pet + Vector3.up * 0.45f, focus + Vector3.up * 0.3f, 0.4f);
            else if (shot == WalkShot.Nook) look = Vector3.Lerp(pet + Vector3.up * 0.6f, focus + Vector3.up * Nook.Up, Nook.Blend);

            if (!_snapped || dt <= 0f)
            {
                _pos = want3;
                _look = look;
                _snapped = true;
                return;
            }
            float p = 1f - Mathf.Exp(-dt * 4.5f);
            _pos = Vector3.Lerp(_pos, want3, p);
            _pos.y = Mathf.Max(_pos.y, g);
            _look = Vector3.Lerp(_look, look, 1f - Mathf.Exp(-dt * 6f));
        }
    }
}
