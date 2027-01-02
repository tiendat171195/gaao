using System;
using System.Collections;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// G109 — dáng điệu riêng của bé (luật ở <see cref="MannerRules"/>, tính từ bộ não): dáng đi, hay quay ra nhìn bạn hay không, chạm / vuốt xong thì làm gì,
    /// dáng lúc rảnh, và cử chỉ của nết riêng (<see cref="RitualAct"/>). Ở đây chỉ diễn.
    /// </summary>
    public sealed partial class PetController
    {
        /// <summary>Dáng điệu lúc này (GardenScene nối InstinctService.Manner). null = bé trung bình như trước.</summary>
        public Func<Manner> MannerOf { get; set; }

        private Manner Ways => MannerOf?.Invoke();

        private float _gazeClock, _turnedT;

        /// <summary>Gọi sau mỗi lần dựng lại hình thú.</summary>
        private void InitManner()
        {
            _gazeClock = UnityEngine.Random.Range(0f, MannerRules.GazeCycle);
            if (_avatar is SpeciesAvatar sa)
            {
                sa.IdleTaste = roll => MannerRules.PickIdle(Ways, PetVoicePlayer.Species, roll);
                sa.IdleRest = () => Ways?.Rest ?? 1f;
            }
        }

        /// <summary>Cộng dáng riêng vào dáng theo nhu cầu. Đang buồn / mệt thì dáng buồn / mệt thắng (người chơi cần đọc được nhu cầu).</summary>
        private void ApplyManner(ref AvatarLook look)
        {
            Manner m = Ways;
            if (m == null) return;
            float calm = 1f - Mathf.Clamp01(look.Slump * 2f + look.Sway);
            look.Bounce = Mathf.Max(look.Bounce, m.Bounce * calm);
            if (_brain.IsMoving) look.Slump = Mathf.Max(look.Slump, m.Low * calm);   // rón rén chỉ lúc đi: đứng yên mà cúi thì giống buồn
        }

        /// <summary>Đứng rảnh: bé quấn người hay quay hẳn ra nhìn bạn, bé thích một mình thì mải việc riêng. true = đang nhìn bạn.</summary>
        private bool GlanceAtOwner(float dt, float speed)
        {
            _turnedT = Mathf.Max(0f, _turnedT - dt);
            if (_cam == null || speed > 0.15f || _brain.Activity != PetActivity.Idle || _brain.Lingering || _turnedT > 0f) return false;
            _gazeClock += dt;
            if (!MannerRules.Glancing(Ways, _gazeClock)) return false;
            if (!(_avatar is SpeciesAvatar sa && sa.IdlePlaying)) FaceTowards(_cam.transform.position);   // đang làm dáng thì chỉ ngoái đầu
            return true;
        }

        /// <summary>Lúc phản ứng với bạn: quay mặt ra bạn, hoặc quay lưng (bé kiêu).</summary>
        private Vector3 ReactPoint()
        {
            Vector3 eye = _cam != null ? _cam.transform.position : transform.position;
            return _turnedT > 0f ? transform.position * 2f - eye : eye;
        }

        /// <summary>Chạm 1 cái: bé đáp lại theo nết của mình.</summary>
        private void AnswerTap()
        {
            Manner m = Ways;
            switch (MannerRules.PickTap(m, UnityEngine.Random.value))
            {
                case TapStyle.Nuzzle:   // đứng yên dụi, mắt híp lâu hơn
                    _brain.Perform(1.8f);
                    _tapGlow = 1.8f;
                    _fx.Hearts(1);
                    PetVoicePlayer.Play(VoiceMood.Content, 0.42f);
                    break;
                case TapStyle.BellyUp when _avatar is SpeciesAvatar sa:
                    _brain.Perform(LoungeMove.Shortest + 0.6f);
                    sa.PlayIdle(IdleAct.RollOver, LoungeMove.Shortest + 0.4f);
                    _fx.Hearts(2);
                    PetVoicePlayer.Play(VoiceMood.Happy, 0.4f);
                    break;
                case TapStyle.StepBack:
                    PetVoicePlayer.Play(VoiceMood.Surprise, 0.28f);
                    LeaveOwner(1.9f, 3f, true, IdleAct.Sit);
                    break;
                case TapStyle.PawBat:
                    _brain.Perform(PetEmotes.Seconds(PetEmote.PawBat) + 0.3f);
                    _avatar.PlayEmote(PetEmote.PawBat);
                    Sfx.PlayVaried(SoundId.Swish, 0.2f, 0.12f);
                    TapVoice();
                    break;
                case TapStyle.TurnAway when _avatar is SpeciesAvatar sa:
                    _brain.Perform(2.8f);
                    _turnedT = 2.8f;
                    _tapGlow = 0f;
                    sa.PlayIdle(IdleAct.Groom, 2.6f);
                    break;
                case TapStyle.Sniff when _avatar is SpeciesAvatar sa:
                    _brain.Perform(1.8f);
                    sa.PlayIdle(IdleAct.Sniff, 1.6f);
                    if (UnityEngine.Random.value < (m?.Chatty ?? 0f)) PetVoicePlayer.Play(VoiceMood.Ask, 0.3f);
                    break;
                default:
                    _avatar.PlayHop();
                    _fx.Hearts(1);
                    TapVoice();
                    break;
            }
        }

        /// <summary>Bạn vừa thôi vuốt.</summary>
        private void AnswerStrokeEnd()
        {
            _fx.Hearts(2);
            switch (MannerRules.PickAfterPet(Ways, UnityEngine.Random.value))
            {
                case AfterPetStyle.AskMore:
                    _brain.Perform(1.6f);
                    _avatar.PlayEmote(PetEmote.PawBat);
                    PetVoicePlayer.Play(VoiceMood.Ask, 0.45f);
                    break;
                case AfterPetStyle.GroomSelf when _avatar is SpeciesAvatar sa:
                    _brain.Perform(2.8f);
                    if ((Ways?.Gaze ?? 1f) < 0.35f) _turnedT = 2.8f;   // bé không quấn người: quay đi mà liếm
                    sa.PlayIdle(IdleAct.Groom, 2.6f);
                    break;
                case AfterPetStyle.WalkOff:
                    LeaveOwner(3f, 2.5f, false, IdleAct.TailFlick);
                    break;
                case AfterPetStyle.Doze:
                    _brain.Perform(1.8f);
                    _tapGlow = 1.8f;
                    _avatar.PlayYawn();
                    PetVoicePlayer.Play(VoiceMood.Sleepy, 0.3f);
                    break;
                default:
                    _avatar.PlayHop();
                    PetVoicePlayer.Play(VoiceMood.Happy, 0.5f, 0.1f);
                    break;
            }
        }

        /// <summary>Đi ra xa bạn `meters` mét rồi đứng lại (`look` = ngoái nhìn bạn).</summary>
        private void LeaveOwner(float meters, float linger, bool look, IdleAct pose)
        {
            Vector3 away = _cam != null ? transform.position - _cam.transform.position : transform.forward;
            away.y = 0f;
            away = Quaternion.Euler(0f, UnityEngine.Random.Range(-45f, 45f), 0f) * (away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward);
            NVec2 to = (transform.position + away * meters).ToGround();
            _brain.React(new InstinctChoice { Drive = PetDrive.WatchPlayer, Target = to, Linger = linger, LookAtPlayer = look, Pose = pose }, transform.position.ToGround());
        }

        // ---------------------------------------------------------------- nết riêng

        /// <summary>Làm cử chỉ của 1 nết riêng. false = lúc này bé không làm được (đang ngủ, ốm, được vuốt...).</summary>
        public bool PerformRitual(RitualAct act)
        {
            if (!IsFree || _stroking || _bathHeld || InCeremony || Floored) return false;
            if (!(_avatar is SpeciesAvatar sa)) return false;
            bool Pose(float seconds, Action play, int hearts = 1)
            {
                if (!_brain.Perform(seconds)) return false;
                play();
                if (hearts > 0) _fx.Hearts(hearts);
                return true;
            }
            switch (act)
            {
                case RitualAct.Spin: return PerformTrick(TrickKind.Spin, 1);
                case RitualAct.Bow: return PerformTrick(TrickKind.Bow, 1);
                case RitualAct.Jump: return PerformTrick(TrickKind.Jump, 1);
                case RitualAct.WashFace: return Pose(PetEmotes.Seconds(PetEmote.WashFace) + 0.2f, () => sa.PlayEmote(PetEmote.WashFace));
                case RitualAct.PawWave: return Pose(2f, () => StartCoroutine(Wave()));
                case RitualAct.Roll: return Pose(LoungeMove.Shortest + 0.6f, () => sa.PlayIdle(IdleAct.RollOver, LoungeMove.Shortest + 0.4f));
                case RitualAct.Stretch: return Pose(2.8f, () => sa.PlayIdle(IdleAct.Stretch, 2.6f));
                case RitualAct.TailWiggle: return Pose(PetEmotes.Seconds(PetEmote.ButtWiggle) + 0.5f, () => sa.PlayEmote(PetEmote.ButtWiggle));
                case RitualAct.Gaze: return Pose(4f, () => sa.PlayIdle(IdleAct.Sit, 3.8f));
                case RitualAct.LookAround: return Pose(2.6f, () => sa.PlayIdle(IdleAct.ScanAround, 2.4f), 0);
                case RitualAct.Sing: return Pose(3f, () => StartCoroutine(Sing()));
                default: return Pose(PetEmotes.Seconds(PetEmote.ShakeOff) + 0.2f, () => { sa.PlayEmote(PetEmote.ShakeOff); Sfx.Play(SoundId.ShakeFur, 0.4f); });
            }
        }

        private IEnumerator Wave()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_dead || _stroking) yield break;
                _avatar.PlayEmote(PetEmote.PawBat);
                yield return new WaitForSeconds(PetEmotes.Seconds(PetEmote.PawBat) + 0.08f);
            }
        }

        private IEnumerator Sing()
        {
            VoiceMood[] song = { VoiceMood.Hello, VoiceMood.Content, VoiceMood.Happy };
            foreach (VoiceMood v in song)
            {
                if (_dead || _stroking) yield break;
                _avatar.PlayCry();
                PetVoicePlayer.Play(v, 0.42f);
                _needFx?.Notes();
                yield return new WaitForSeconds(0.85f);
            }
        }
    }
}
