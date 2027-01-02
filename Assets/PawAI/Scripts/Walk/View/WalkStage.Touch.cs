using PawAI.Core.Audio;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    // Chạm cảnh dọc đường (23/12): chạm 1 cái là cảnh đáp lại (WalkTouch), bé ngoái nhìn theo; đàn chim phía trước cũng làm bé để ý.
    public sealed partial class WalkStage
    {
        private WalkTouch _touch;
        private Vector3 _glance;
        private float _glanceT;
        private int _pokes, _pats;
        private bool _glancing;

        private Touched Poke(Vector2 screen)
        {
            if (_touch == null) return Touched.None;
            Touched k = _touch.Poke(screen, out Vector3 at);
            if (k == Touched.None) return k;
            LookAt(at);
            if (k == Touched.Tree) Did(WalkWish.Trees);
            else if (k == Touched.Flower) Did(WalkWish.Flowers);
            else if (k == Touched.Puddle) Did(WalkWish.Puddle);
            else if (k == Touched.Star) Did(WalkWish.Stars);
            else if (k == Touched.Snow)
            {
                Did(WalkWish.SnowPlay);
                if (++_pats % 3 == 1 && _runner.Phase == WalkPhase.Walking) _pet.Avatar.PlayHop();   // bé nhảy chồm theo bột tuyết
            }
            // bé đang dừng ngắm cảnh: chạm nước, chạm hoa ngay trước mặt thì với tay khều theo
            if (_runner.Phase == WalkPhase.Linger && !_moments.Active && (k == Touched.Water || k == Touched.Flower) && (at - _pet.Center).magnitude < 2f) _pet.Avatar.PlayEmote(PetEmote.PawBat);
            return k;
        }

        /// <summary>Bé nhìn gì: chỗ bạn vừa chạm, rồi tới đàn chim phía trước. Đang diễn khoảnh khắc / rủ vào chốn nhỏ / ngồi ở chốn nhỏ thì chỗ khác lo.</summary>
        private void UpdateGlance(float dt)
        {
            _glanceT -= dt;
            WalkPhase ph = _runner.Phase;
            bool free = !_moments.Active && ph != WalkPhase.Sniff && ph != WalkPhase.AtNook;
            Vector3? to = !free ? null : _glanceT > 0f ? _glance : _peeks?.Glance ?? _wonders?.Glance ?? _life?.Glance;
            if (to.HasValue) _pet.LookOverride = to;
            else if (_glancing && free) _pet.LookOverride = null;
            _glancing = to.HasValue;
        }

        /// <summary>Chốn nhỏ gọi (tiếng vọng, tiếng chuông): đàn chim vút lên từ phía trước mặt, băng chéo qua khung cảnh.</summary>
        private void FlushBirds()
        {
            WalkNook k = _runner.Nook;
            if (k == null || _life == null) return;
            NVec2 d = NVec2.Normalize(k.Look - k.At), side = new NVec2(d.Y, -d.X), q = k.At + d * 8f - side * 5f;
            float y = Mathf.Max(_runner.Map.Height(q.X, q.Y), _runner.Map.Height(k.At.X, k.At.Y) - 2.5f) + 0.5f;
            NVec2 way = side + d * 0.7f;
            _life.Release(new Vector3(q.X, y, q.Y), new Vector2(way.X, way.Y), 6);
        }
    }
}
