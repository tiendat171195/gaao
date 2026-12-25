using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Tiếng của thân bé khi cử động (24/12, G73): bước, bật nhảy, đáp, nằm xuống, trở dậy — phát đúng khung hình bàn chân chạm đất
    /// (bộ chuyển động báo qua <see cref="BodyTouch"/>), chọn tiếng theo mặt đất đang giẫm: cỏ, đất, đá, gỗ, cát, lá khô, nước.
    /// Bé có thân tạm (không có bộ chuyển động) thì đếm nhịp theo tốc độ. Gắn vào GameObject của avatar, mỗi màn chơi 1 cách hỏi mặt đất.
    /// </summary>
    public sealed class PetBodyAudio : MonoBehaviour
    {
        /// <summary>Đang giẫm lên gì (null = cỏ).</summary>
        public Func<Vector3, StepGround> Ground { get; set; }

        /// <summary>To nhỏ chung: vườn 1, đi dạo 1,1, trong trận 0,7 (nhường tiếng đòn).</summary>
        public float Volume { get; set; } = 1f;

        /// <summary>Mặt đất ướt 0..1 (mưa): bước nào cũng thêm chút nước.</summary>
        public float Wet { get; set; }

        /// <summary>Lúc này đừng phát (đang bơi, đang ở màn khác).</summary>
        public Func<bool> Muted { get; set; }

        /// <summary>Tiếng của bé đối thủ lệch sang 1 bên (-1..1).</summary>
        public float Pan { get; set; }

        private IPetAvatar _avatar;
        private float _stepAt = -1f, _speed, _beat;
        private Vector3 _last;

        public static PetBodyAudio Attach(GameObject host, IPetAvatar avatar, Func<Vector3, StepGround> ground = null, float volume = 1f)
        {
            PetBodyAudio a = host.GetComponent<PetBodyAudio>();
            if (a == null) a = host.AddComponent<PetBodyAudio>();
            a._avatar = avatar;
            a.Ground = ground;
            a.Volume = volume;
            a._last = host.transform.position;
            return a;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _avatar == null) return;
            Vector3 at = transform.position, d = at - _last;
            _last = at;
            d.y = 0f;
            _speed = Mathf.Lerp(_speed, Mathf.Min(12f, d.magnitude / dt), 1f - Mathf.Exp(-dt * 12f));
            bool muted = Volume <= 0.01f || (Muted != null && Muted());
            if (!(_avatar is SpeciesAvatar sa) || sa.Touches == null)
            {
                if (!muted) Beat(dt);
                return;
            }
            for (int i = 0; i < sa.Touches.Count && !muted; i++) On(sa.Touches[i]);
            sa.Touches.Clear();   // avatar đứng hình (cảnh dừng) thì không kêu lại
        }

        private void On(BodyTouch t)
        {
            switch (t.Kind)
            {
                case BodyTouchKind.Step: Step(t.Force, t.Paw >= 2); break;
                case BodyTouchKind.Jump: Sfx.Play(SoundId.JumpUp, Volume * (0.2f + 0.3f * t.Force), 1f, Pan); break;
                case BodyTouchKind.Land:
                    StepGround g = Where();
                    if (g == StepGround.Water) Sfx.Play(SoundId.SplashSmall, Volume * (0.3f + 0.4f * t.Force), 1f, Pan);
                    else Sfx.Play(StepSound(g), Volume * (0.3f + 0.4f * t.Force), 0.85f, Pan);   // tiếng mặt đất + tiếng bịch của thân
                    Sfx.Play(t.Force > 0.75f ? SoundId.LandHeavy : SoundId.LandSoft, Volume * (0.2f + 0.45f * t.Force), 1f, Pan);
                    break;
                case BodyTouchKind.Lie: Sfx.Play(SoundId.LieDown, Volume * 0.5f, 1f, Pan); break;
                case BodyTouchKind.Rise: Sfx.Play(SoundId.Shuffle, Volume * 0.4f, 1f, Pan); break;
            }
        }

        /// <summary>
        /// 1 bàn chân đặt xuống. Chân sau nhẹ hơn (mèo đặt chân sau đúng vào vết chân trước); chạy nhanh thì 2 chân chạm gần như cùng lúc
        /// chỉ nghe 1 tiếng.
        /// </summary>
        private void Step(float force, bool hind)
        {
            float now = Time.unscaledTime, gap = Mathf.Lerp(0.11f, 0.075f, force);
            if (now - _stepAt < gap) return;
            _stepAt = now;
            StepGround g = Where();
            float hard = g == StepGround.Wood || g == StepGround.Stone ? 0.8f : g == StepGround.Water || g == StepGround.Leaves ? 1.15f : 1f;
            float v = Volume * hard * Mathf.Lerp(0.17f, 0.42f, force) * (hind ? 0.65f : 1f) * UnityEngine.Random.Range(0.85f, 1.08f);
            Sfx.Play(StepSound(g), v, hind ? 0.95f : 1.03f, Pan);
            if (Wet > 0.25f && g != StepGround.Water && UnityEngine.Random.value < 0.6f * Wet) Sfx.Play(SoundId.StepWater, v * 0.45f * Wet, 1.1f, Pan);
        }

        /// <summary>Thân tạm: đi nhanh thì bước dồn.</summary>
        private void Beat(float dt)
        {
            if (_speed < 0.4f)
            {
                _beat = 0.08f;
                return;
            }
            if ((_beat -= dt) > 0f) return;
            _beat = Mathf.Clamp(0.5f / _speed, 0.14f, 0.42f) * UnityEngine.Random.Range(0.94f, 1.06f);
            Step(Mathf.Clamp01(_speed / 3.6f), false);
        }

        private StepGround Where() => Ground != null ? Ground(transform.position) : StepGround.Grass;

        public static SoundId StepSound(StepGround g)
        {
            switch (g)
            {
                case StepGround.Dirt: return SoundId.StepDirt;
                case StepGround.Stone: return SoundId.StepStone;
                case StepGround.Wood: return SoundId.StepWood;
                case StepGround.Sand: return SoundId.StepSand;
                case StepGround.Leaves: return SoundId.StepLeaves;
                case StepGround.Water: return SoundId.StepWater;
                default: return SoundId.StepGrass;
            }
        }
    }
}
