using PawAI.Core.Unity;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Thác + suối sống động (16/12, Dat: "tôi cần suối chạy thật (có dòng chảy)") — thêm hạt nước bên cạnh shader nước chảy (PawAI/Water):
    ///  * mép thác: giọt nước lấp lánh rơi theo làn nước đổ xuống;
    ///  * chân thác: bụi nước bắn tung (giọt nhỏ văng lên rồi rơi) + vòng bọt loang trên vũng + làn hơi nước mờ bốc lên chậm;
    ///  * mạch nước đầu suối: vòng gợn sủi nhẹ;
    ///  * cửa suối đổ vào hồ: bọt li ti trôi ra giữa hồ.
    /// Ít hạt (≤ ~60 cùng lúc), máy yếu còn một nửa. Đêm thì hạt tối đi theo trời (không phát sáng như đèn).
    /// </summary>
    public sealed class GardenWaterfallFx : MonoBehaviour
    {
        private static readonly Color Spray = new Color(0.86f, 0.93f, 0.98f, 0.8f);
        private static readonly Color Foam = new Color(0.92f, 0.96f, 0.98f, 0.6f);
        private static readonly Color Mist = new Color(0.9f, 0.95f, 1f, 0.22f);

        private GlowFx _fx;
        private Vector3 _lip, _foot, _spring, _mouth;
        private Vector3 _down, _mouthDir;
        private bool _ready, _low;
        private float _sprayIn, _dropIn, _ringIn, _mistIn, _springIn, _mouthIn;

        public static GardenWaterfallFx Create(Transform parent, GardenScenery scenery, bool low)
        {
            var go = new GameObject("WaterfallFx");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<GardenWaterfallFx>();
            w._fx = GlowFx.Create(go.transform, low ? 90 : 180);
            w._low = low;
            w.Setup(scenery != null ? scenery.Terrain : null);
            return w;
        }

        private void Setup(GardenTerrain t)
        {
            if (t == null) return;
            NVec2 lip = TerrainMath.PolylinePoint(t.Stream, t.CascadeAlong - 0.12f, out NVec2 dir);
            _lip = new Vector3(lip.X, t.HeightAt(lip) + GardenTerrain.StreamWater, lip.Y);
            System.Numerics.Vector3 f = t.FallFoot();
            _foot = new Vector3(f.X, f.Y, f.Z);
            _down = new Vector3(dir.X, 0f, dir.Y);
            NVec2 sp = t.Stream[0];
            _spring = new Vector3(sp.X, t.HeightAt(sp) + GardenTerrain.StreamWater + 0.01f, sp.Y);
            NVec2 m = t.StreamMouth(out NVec2 md);
            _mouth = new Vector3(m.X, t.WaterLevel + 0.012f, m.Y);
            _mouthDir = new Vector3(md.X, 0f, md.Y);
            _ready = true;
        }

        /// <summary>`night` 0 = ngày .. 1 = đêm (DayNightView.Night).</summary>
        public void Step(float dt, bool paused, float night)
        {
            if (!_ready || paused || dt <= 0f) return;
            float rate = _low ? 0.5f : 1f;
            night = Mathf.Clamp01(night);
            float lit = Mathf.Lerp(1f, 0.35f, night);
            Color spray = Tint(Spray, lit), foam = Tint(Foam, lit), mist = Tint(Mist, lit);
            var side = new Vector3(-_down.z, 0f, _down.x);

            // mép thác: giọt nước rơi theo làn nước
            if ((_dropIn -= dt) <= 0f)
            {
                _dropIn = 0.12f / rate;
                Vector3 p = _lip + side * Random.Range(-0.14f, 0.14f) + _down * 0.04f;
                _fx.Emit(new Glow
                {
                    Pos = p, Vel = _down * Random.Range(0.35f, 0.6f) + Vector3.up * Random.Range(0f, 0.15f),
                    Color = spray, EndColor = spray, Size = 0.018f, EndSize = 0.012f, Life = 0.45f, Gravity = 9f, Drag = 0.2f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.45f,
                });
            }
            // chân thác: bụi nước bắn tung
            if ((_sprayIn -= dt) <= 0f)
            {
                _sprayIn = 0.045f / rate;
                Vector2 d = Random.insideUnitCircle;
                var out_ = new Vector3(d.x, 0f, d.y) * 0.5f + _down * 0.35f;
                _fx.Emit(new Glow
                {
                    Pos = _foot + side * Random.Range(-0.12f, 0.12f) + Vector3.up * 0.02f,
                    Vel = out_ * Random.Range(0.4f, 0.9f) + Vector3.up * Random.Range(0.7f, 1.4f),
                    Color = spray, EndColor = new Color(spray.r, spray.g, spray.b, 0f), Size = Random.Range(0.016f, 0.03f), EndSize = 0.01f,
                    Life = Random.Range(0.35f, 0.6f), Gravity = 7f, Drag = 0.6f, Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.5f,
                });
            }
            // vòng bọt loang trên vũng
            if ((_ringIn -= dt) <= 0f)
            {
                _ringIn = 0.4f / rate;
                Vector3 at = _foot + _down * Random.Range(0.02f, 0.12f) + side * Random.Range(-0.08f, 0.08f);
                at.y = _foot.y + 0.008f;
                _fx.Ring(at, foam, 0.05f, Random.Range(0.28f, 0.4f), 1.3f, true);
            }
            // hơi nước mờ bốc lên chậm
            if ((_mistIn -= dt) <= 0f)
            {
                _mistIn = 0.35f / rate;
                _fx.Emit(new Glow
                {
                    Pos = _foot + side * Random.Range(-0.15f, 0.15f) + Vector3.up * 0.08f,
                    Vel = Vector3.up * Random.Range(0.08f, 0.18f) + _down * 0.08f,
                    Color = mist, EndColor = new Color(mist.r, mist.g, mist.b, 0f), Size = 0.12f, EndSize = 0.42f,
                    Life = 2.2f, Drag = 0.4f, Shape = GlowShape.Dot, Facing = GlowFacing.Camera, Opacity = 0.3f, FadeIn = 0.35f,
                });
            }
            // mạch nước đầu suối: vòng sủi nhẹ
            if ((_springIn -= dt) <= 0f)
            {
                _springIn = 1.1f;
                Vector2 d = Random.insideUnitCircle * 0.12f;
                _fx.Ring(_spring + new Vector3(d.x, 0f, d.y), foam, 0.02f, 0.22f, 1.4f, true);
            }
            // cửa suối: bọt li ti trôi ra giữa hồ (22/12: vệt dài cũ nhìn như thanh trắng)
            if ((_mouthIn -= dt) <= 0f)
            {
                _mouthIn = 0.7f / rate;
                Vector3 sideM = new Vector3(-_mouthDir.z, 0f, _mouthDir.x);
                _fx.Emit(new Glow
                {
                    Pos = _mouth + sideM * Random.Range(-0.15f, 0.15f), Vel = (_mouthDir + sideM * Random.Range(-0.35f, 0.35f)) * Random.Range(0.12f, 0.2f),
                    Color = foam, EndColor = new Color(foam.r, foam.g, foam.b, 0f), Size = Random.Range(0.02f, 0.035f), EndSize = 0.05f, Life = 2.6f, Drag = 0.3f,
                    Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.35f, FadeIn = 0.15f,
                });
            }
        }

        private static Color Tint(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
