using PawAI.Garden;
using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Camera công viên (G105, toạ độ trong cảnh): nhìn theo bé mình từ trên cao chếch xuống, hướng giữ nguyên cho dễ chạm chỗ muốn tới.
    /// 1 ngón kéo = xoay / ngước, 2 ngón chụm = xa gần. Bé chơi với bé khác thì nhìn vào giữa 2 bé.
    /// </summary>
    public sealed class ParkCamera
    {
        public const float Near = 3.2f, Far = 15f, Low = 9f, High = 68f, Fov = 50f;

        private float _yaw, _pitch = 30f, _dist = 8.2f, _shownDist = 8.2f, _lift;
        private Vector3 _at;

        public Vector3 Position { get; private set; }
        public Vector3 Look { get; private set; }

        public void Drag(float dx, float dy)
        {
            _yaw = Mathf.Repeat(_yaw + dx * 0.24f, 360f);
            _pitch = Mathf.Clamp(_pitch - dy * 0.16f, Low, High);
        }

        /// <summary>&gt; 1 = lại gần.</summary>
        public void Pinch(float ratio) => _dist = Mathf.Clamp(_dist / Mathf.Max(0.01f, ratio), Near, Far);

        public void Snap(Vector3 focus)
        {
            _at = focus;
            Tick(focus, 0f);
        }

        public void Tick(Vector3 focus, float dt)
        {
            _at = Vector3.Lerp(_at, focus, 1f - Mathf.Exp(-5f * dt));
            _shownDist = Mathf.Lerp(_shownDist, _dist, 1f - Mathf.Exp(-9f * dt));
            Look = _at + Vector3.up * 0.55f;
            Vector3 back = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;
            // né thân cây, cột: có vật ngay cạnh ống kính thì nhích lên cao cho khỏi bị che kín màn
            Vector3 p = Look + back * _shownDist;
            bool close = false;
            foreach (System.Numerics.Vector3 b in ParkMap.Blockers)
                close |= (new Vector2(p.x - b.X, p.z - b.Y)).magnitude < b.Z + 0.5f;
            _lift = dt <= 0f ? (close ? 1f : 0f) : Mathf.MoveTowards(_lift, close ? 1f : 0f, dt * 2f);
            p.y += _lift * 0.9f;
            p.y = Mathf.Max(p.y, ParkMap.Height(p.x, p.z) + 0.45f);
            Position = p;
        }
    }
}
