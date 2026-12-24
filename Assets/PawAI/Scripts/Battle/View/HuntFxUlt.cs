using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G72 — sau hoạt cảnh cận mặt, chiêu phải nổ to cho xứng: từ chỗ bé, một đợt sóng hệ lan ra khắp bãi, đi tới đâu trụ lửa / cột nước / tia nắng / gai thép /
    /// khe bóng tối trồi lên tới đó, rồi hạt hệ rơi lất phất thêm một lúc. Chỉ là hình: sát thương vẫn do trận tính.
    /// </summary>
    public sealed partial class HuntFx
    {
        private const float WaveSeconds = 0.62f, WaveReach = 8.6f, RainSeconds = 1.5f;
        private const int WaveRows = 5;

        private float _waveT = -1f, _accRain;
        private int _waveRow;
        private Vector3 _waveAt;

        private void StartWave(Vector3 at)
        {
            _waveT = 0f;
            _waveRow = 0;
            _waveAt = new Vector3(at.x, Ground(0f, 0f).y, at.z);
            Vector3 c = _waveAt;
            _g.Flash(c + Vector3.up * 0.7f, GlowFx.Hdr(_pal.Core, 0.8f), 4.5f, 0.16f);
            _g.Emit(new Glow { Pos = c + Vector3.up * 0.02f, Size = 5f, EndSize = 6.4f, Life = 1.4f, Color = GlowFx.Hdr(_pal.Main, 1.1f), EndColor = GlowFx.Hdr(_pal.Main, 0.12f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.35f });
            for (int i = 0; i < 4; i++) _g.Ring(c + Vector3.up * 0.16f, GlowFx.Hdr(i % 2 == 0 ? _pal.Main : _pal.Core, 0.75f), 0.6f, 7f + 3.2f * i, 0.42f + 0.13f * i, true);
            _g.Burst(c + Vector3.up * 0.6f, _pal.Core, 40, 11f, 0.1f, 0.7f, _pal.Main, 5f, 1.1f, true);
        }

        /// <summary>Mỗi khung hình (giờ của trận, nên lúc trận chạy chậm sóng cũng lan chậm).</summary>
        private void DrawWave(float dt)
        {
            if (_waveT < 0f) return;
            _waveT += dt;
            while (_waveRow < WaveRows && _waveT >= WaveSeconds * _waveRow / WaveRows)
            {
                float r = WaveReach * (_waveRow + 0.9f) / WaveRows;
                int n = 5 + _waveRow * 2;
                float off = Random.Range(0f, 360f);
                for (int i = 0; i < n; i++)
                {
                    float a = (off + 360f * i / n + Random.Range(-9f, 9f)) * Mathf.Deg2Rad;
                    Erupt(_waveAt + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * Random.Range(0.92f, 1.08f)), 1.15f - 0.11f * _waveRow);
                }
                _waveRow++;
            }
            float rain = 1f - _waveT / RainSeconds;
            if (rain <= 0f)
            {
                _waveT = -1f;
                return;
            }
            for (int n = Rate(ref _accRain, 70f * rain, dt); n > 0; n--)
            {
                Vector2 p = Random.insideUnitCircle * 5.5f;
                Rain(_waveAt + new Vector3(p.x, 0f, p.y));
            }
        }

        /// <summary>1 cột hệ trồi lên khỏi đất.</summary>
        private void Erupt(Vector3 at, float k)
        {
            Vector3 up = Vector3.up;
            _g.Ring(at + up * 0.02f, GlowFx.Hdr(_pal.Main, 0.7f), 0.2f, 1.5f * k, 0.3f, true);
            switch (_el)
            {
                case BattleElement.Fire:
                    for (int i = 0; i < 3; i++)
                        _g.Emit(new Glow { Pos = at + Jitter(0.12f), Vel = up * Random.Range(2.5f, 5.5f) * k, Size = Random.Range(0.8f, 1.2f) * k, EndSize = 0.25f, Life = Random.Range(0.35f, 0.6f), Drag = 1.6f, Color = GlowFx.Hdr(_pal.Main, 0.7f), EndColor = GlowFx.Hdr(_pal.Edge, 0.5f), Shape = GlowShape.Flame, Angle = Random.Range(-12f, 12f), Opacity = 0.5f });
                    _g.Burst(at + up * 0.3f, _pal.Core, 4, 4.5f, 0.05f, 0.5f, _pal.Main, 3f, 1f, true);
                    break;
                case BattleElement.Water:
                    _g.Beam(at, at + up * (2.1f * k), GlowFx.Hdr(_pal.Main, 0.6f), 0.55f * k, 0.32f, 0.12f, GlowFx.Hdr(_pal.Main, 0.25f));
                    for (int i = 0; i < 7; i++)   // tia nước tóe lên thành hình ô rồi rơi xuống
                        _g.Emit(new Glow { Pos = at + up * 0.1f, Vel = up * Random.Range(4f, 6.5f) * k + Jitter(1.5f), Size = 0.09f * k, EndSize = 0.04f, Stretch = 3.2f, Life = Random.Range(0.45f, 0.7f), Gravity = 11f, Color = GlowFx.Hdr(_pal.Core, 0.9f), EndColor = GlowFx.Hdr(_pal.Main, 0.7f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    _g.Emit(new Glow { Pos = at + up * 0.35f, Vel = up * 0.8f, Size = 0.5f * k, EndSize = 1.5f * k, Life = 0.5f, Color = GlowFx.Hdr(_pal.Core, 0.3f), EndColor = GlowFx.Hdr(_pal.Main, 0.08f), Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Opacity = 0.3f });
                    break;
                case BattleElement.Light:
                    _g.Beam(at + up * 7f, at, GlowFx.Hdr(_pal.Main, 0.5f), 0.6f * k, 0.36f, 0.1f);
                    _g.Beam(at + up * 7f, at, GlowFx.Hdr(_pal.Core, 0.6f), 0.18f * k, 0.3f, 0.03f);
                    _g.Twinkle(at + up * 0.25f, _pal.Core, 0.9f * k, 0.4f);
                    break;
                case BattleElement.Steel:
                    for (int i = 0; i < 3; i++)   // chùm gai thép đâm lên
                    {
                        Vector3 d = (up + Jitter(0.45f)).normalized * (Random.Range(1.1f, 1.9f) * k);
                        _g.Emit(new Glow { Pos = at + d * 0.5f, Axis = d, Size = 0.34f * k, EndSize = 0.2f * k, Life = Random.Range(0.4f, 0.55f), Color = GlowFx.Hdr(_pal.Core, 0.75f), EndColor = GlowFx.Hdr(_pal.Main, 0.35f), Shape = GlowShape.Shard, Facing = GlowFacing.Axis, Opacity = 0.7f });
                    }
                    _g.Burst(at + up * 0.3f, _pal.Edge, 5, 6f, 0.05f, 0.4f, GlowFx.Hdr(_pal.Edge, 0.4f), 9f, 1f, true);
                    break;
                case BattleElement.Shadow:
                    _g.Emit(new Glow { Pos = at + up * 0.4f, Vel = up * 1.6f, Size = 0.8f * k, EndSize = 2f * k, Life = 0.6f, Drag = 1.5f, Color = GlowFx.Hdr(_pal.Main, 0.5f), EndColor = GlowFx.Hdr(_pal.Main, 0.08f), Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 60f, Opacity = 0.55f });
                    Vector3 s = (up * 1.5f + Jitter(0.9f)) * k;
                    _g.Emit(new Glow { Pos = at + up * 0.7f, Axis = s, Size = 0.5f * k, EndSize = 0.05f, Life = 0.32f, Color = GlowFx.Hdr(_pal.Core, 0.9f), EndColor = _pal.Main, Shape = GlowShape.Slash, Facing = GlowFacing.Axis });
                    break;
                default:
                    _g.Beam(at, at + up * (1.8f * k), GlowFx.Hdr(_pal.Main, 0.7f), 0.5f * k, 0.3f, 0.08f);
                    _g.Twinkle(at + up * 0.8f, _pal.Core, 0.7f * k, 0.4f);
                    break;
            }
        }

        /// <summary>Hạt hệ lất phất quanh bãi sau tiếng nổ: tàn lửa bay lên, giọt nước rơi, lông vũ, vụn thép lấp lánh, tro tím.</summary>
        private void Rain(Vector3 at)
        {
            Vector3 up = Vector3.up;
            switch (_el)
            {
                case BattleElement.Fire:
                    _g.Emit(new Glow { Pos = at + up * Random.Range(0f, 0.6f), Vel = up * Random.Range(1.2f, 3f) + Jitter(0.5f), Size = Random.Range(0.05f, 0.11f), EndSize = 0.02f, Life = Random.Range(0.6f, 1.1f), Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Main, 0.7f), FadeIn = 0.1f });
                    break;
                case BattleElement.Water:
                    _g.Emit(new Glow { Pos = at + up * Random.Range(2.6f, 4.2f), Vel = Vector3.down * Random.Range(4f, 6f), Size = 0.045f, EndSize = 0.03f, Stretch = 5f, Life = 0.6f, Color = GlowFx.Hdr(_pal.Core, 0.8f), EndColor = GlowFx.Hdr(_pal.Main, 0.6f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                    break;
                case BattleElement.Light:
                    bool feather = Random.value < 0.4f;
                    _g.Emit(new Glow { Pos = at + up * Random.Range(1f, 3f), Vel = Vector3.down * Random.Range(0.5f, 1.2f) + Jitter(0.4f), Size = feather ? 0.32f : 0.16f, EndSize = feather ? 0.26f : 0.05f, Life = Random.Range(0.8f, 1.3f), Color = GlowFx.Hdr(_pal.Core, 0.8f), EndColor = GlowFx.Hdr(_pal.Main, 0.6f), Shape = feather ? GlowShape.Feather : GlowShape.Star, Angle = Random.Range(0f, 360f), Spin = Random.Range(-140f, 140f), FadeIn = 0.2f });
                    break;
                case BattleElement.Steel:
                    _g.Emit(new Glow { Pos = at + up * Random.Range(1.5f, 3f), Vel = Vector3.down * Random.Range(1f, 2.4f) + Jitter(0.6f), Size = Random.Range(0.08f, 0.16f), EndSize = 0.05f, Life = Random.Range(0.6f, 1f), Color = GlowFx.Hdr(_pal.Core, 0.8f), EndColor = GlowFx.Hdr(Random.value < 0.4f ? _pal.Edge : _pal.Main, 0.7f), Shape = GlowShape.Shard, Angle = Random.Range(0f, 360f), Spin = Random.Range(-500f, 500f), FadeIn = 0.15f });
                    break;
                default:
                    _g.Emit(new Glow { Pos = at + up * Random.Range(0.2f, 2.4f), Vel = up * Random.Range(0.2f, 0.9f) + Jitter(0.5f), Size = Random.Range(0.06f, 0.13f), EndSize = 0.02f, Life = Random.Range(0.7f, 1.2f), Color = _pal.Core, EndColor = GlowFx.Hdr(_pal.Main, 0.6f), Shape = Random.value < 0.4f ? GlowShape.Star : GlowShape.Dot, Spin = 90f, FadeIn = 0.2f });
                    break;
            }
        }
    }
}
