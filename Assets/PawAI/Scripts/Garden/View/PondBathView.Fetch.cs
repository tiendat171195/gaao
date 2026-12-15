using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.AI;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bơi ra vớt bóng rơi xuống hồ (Dat 12/12). Như lúc tắm, view cầm thân bé (lòng hồ không nằm trên NavMesh):
    /// từ bãi cát lội / bơi thẳng ra chỗ quả bóng đang nổi (bám theo bóng trôi), ngậm bóng, bơi về, đi hẳn lên cỏ rồi nhả bóng
    /// (bờ cát dốc: nhả ở mép nước thì bóng lăn ngược xuống hồ), lắc mình văng nước, trả thân cho NavMeshAgent.
    /// Luật vị trí / tốc độ ở <see cref="PondFetchRules"/>; ToyPlayground quyết lúc nào cho bé bơi + thưởng lượt chơi.
    /// </summary>
    public sealed partial class PondBathView
    {
        private enum FetchStage { None, Out, Grab, Back, Up, Shake }

        private FetchStage _fs;
        private BallView _fBall;
        private Action<bool> _fDone;
        private float _fT, _fStageT, _fWarm;
        private bool _fGot;

        /// <summary>Đang bơi ra vớt bóng (kể cả lúc lên bờ lắc mình).</summary>
        public bool Fetching => _fs != FetchStage.None;

        /// <summary>
        /// Bắt đầu vớt bóng `ball` đang nổi trong hồ. Bé phải đứng gần bãi tắm. `done(true)` = đã nhả bóng trên cỏ,
        /// `done(false)` = bỏ dở (bị gọi đi chỗ khác, bóng bị bạn nhặt, bơi lâu quá). false = không bơi được (vườn phẳng cũ, xa bãi tắm...).
        /// </summary>
        public bool BeginFetch(BallView ball, IPetAvatar avatar, PetDna dna, Action<bool> done)
        {
            if (_controls || ball == null || avatar == null) return false;
            GardenTerrain t = GardenGround.Terrain;
            if (t == null || _agent == null || !_agent.isOnNavMesh) return false;
            NVec2 here = transform.position.ToGround();
            if (NVec2.Distance(here, PondFetchRules.Entry(t.Pond)) > MaxEntryDistance) return false;
            float body = avatar.HeadTop.y - transform.position.y;
            if (!(body > 0.1f)) body = 0.6f;   // (cả NaN)
            _species = dna != null ? (Species)dna.Species : Species.Cat;
            _terrain = t;
            _plan = new BathPlan { Style = BathStyle.Swim, Entry = here, BodyHeight = Mathf.Clamp(body, 0.2f, 1.6f) };
            _fBall = ball;
            _fDone = done;
            _fGot = false;
            _fT = 0f;
            _inWater = false;
            _wakeT = 0f;
            _stepT = 0.2f;
            _beat = 0.3f;
            _beats = 0;
            _speed = 0f;
            _last = transform.position;
            _yFix = transform.position.y - _plan.RootHeight(t, here);
            Anchor = transform.position;
            _agent.isStopped = true;
            _agent.ResetPath();
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _controls = true;
            _handling = false;
            SetFetch(FetchStage.Out);
            avatar.PlayHop();   // nhún 1 cái rồi phóng xuống nước
            Sfx.PlayVaried(SoundId.Pounce, 0.35f);
            return true;
        }

        private void SetFetch(FetchStage s)
        {
            _fs = s;
            _fStageT = 0f;
            _fWarm = 0f;
        }

        /// <summary>Mỗi frame lúc đang vớt bóng (PondBathView.Step gọi). true = còn cầm thân.</summary>
        private bool DriveFetch(float dt, PetActivity activity, IPetAvatar avatar)
        {
            _fT += dt;
            _fStageT += dt;
            _fWarm += dt;
            if (_fs == FetchStage.Back && _fGot && (_fBall == null || _fBall.Free || _fBall.Held)) _fGot = false;   // bóng rơi khỏi miệng giữa đường
            bool lost = _fBall == null || _fBall.Held || (!_fGot && !_fBall.Free);   // bạn nhặt bóng lên / bóng bị lấy mất
            bool called = activity != PetActivity.Playing;                           // bạn gọi bé làm việc khác
            if ((_fs == FetchStage.Out || _fs == FetchStage.Grab) && (lost || called || _fT > PondFetchRules.GiveUpSeconds))
                SetFetch(FetchStage.Back);   // quay về tay không

            NVec2 here = transform.position.ToGround();
            NVec2 face = new NVec2(transform.forward.x, transform.forward.z);
            NVec2 p = here;
            switch (_fs)
            {
                case FetchStage.Out:
                {
                    NVec2 ball = _fBall.transform.position.ToGround();
                    NVec2 d = ball - here;
                    float reach = PondFetchRules.Reach(_plan.BodyHeight);
                    if (d.Length() <= reach)
                    {
                        SetFetch(FetchStage.Grab);
                        avatar.PlayEat();   // cúi xuống đớp
                        break;
                    }
                    NVec2 goal = ball - NVec2.Normalize(d) * (reach * 0.9f);
                    p = PondFetchRules.Step(here, goal, PondFetchRules.SwimOut, _fWarm, dt, out _);
                    face = d;
                    break;
                }
                case FetchStage.Grab:
                {
                    NVec2 ball = _fBall.transform.position.ToGround();
                    face = ball - here;
                    if (!_fGot && _fStageT >= 0.25f)
                    {
                        _fGot = true;
                        _fBall.CarryWith(() => avatar.MouthPosition);
                        Ring(_fBall.transform.position, 0.05f, 0.4f, 0.7f);
                        Spray(Surface(_fBall.transform.position), 6, 1f, 0.5f, 0.03f, 0.5f);
                        PetVoicePlayer.Play(VoiceMood.Happy, 0.35f, 0.1f);
                    }
                    if (_fStageT >= 0.5f) SetFetch(FetchStage.Back);
                    break;
                }
                case FetchStage.Back:
                {
                    NVec2 entry = _plan.Entry;
                    face = entry - here;
                    p = PondFetchRules.Step(here, entry, _fGot ? PondFetchRules.SwimBack : PondFetchRules.SwimOut, _fWarm, dt, out bool at);
                    if (at) SetFetch(_fGot ? FetchStage.Up : FetchStage.Shake);
                    break;
                }
                case FetchStage.Up:   // đi hẳn lên cỏ rồi mới nhả bóng
                {
                    NVec2 drop = PondFetchRules.DropPoint(_terrain.Pond);
                    face = drop - here;
                    p = PondFetchRules.Step(here, drop, PondFetchRules.WalkUp, _fWarm, dt, out bool at);
                    if (at)
                    {
                        if (_fBall != null && !_fBall.Free && !_fBall.Held)
                        {
                            var fwd = new Vector3(face.X, 0f, face.Y);
                            _fBall.Drop(fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.zero, 0.35f, 0.5f);
                        }
                        SetFetch(FetchStage.Shake);
                    }
                    break;
                }
                case FetchStage.Shake:
                {
                    if (_fStageT < dt * 1.5f)
                    {
                        avatar.PlayBathe();
                        Sfx.PlayVaried(SoundId.Splash, 0.35f, 0.1f);
                        ShakeDroplets(24);
                        _wet.Shake();
                    }
                    if (_fStageT >= 1.1f)
                    {
                        bool ok = _fGot && _fBall != null && _fBall.Free;
                        EndFetch(avatar);
                        _fDone?.Invoke(ok);
                        _fDone = null;
                        return false;
                    }
                    break;
                }
            }
            Place(p, face.LengthSquared() > 1e-6f ? NVec2.Normalize(face) : new NVec2(transform.forward.x, transform.forward.z), dt, avatar);
            if (_inWater) FetchWake(dt);
            else WaterSteps(dt);
            return true;
        }

        /// <summary>Đang bơi: vệt sóng sau lưng + chân khua nước lách tách; còn lội chỗ nông thì tiếng bì bõm (WaterSteps).</summary>
        private void FetchWake(float dt)
        {
            NVec2 p = transform.position.ToGround();
            if (_plan.FloatAmount(_terrain.WaterDepth(p)) <= 0.5f)
            {
                WaterSteps(dt);
                return;
            }
            Vector3 pos = transform.position, fwd = transform.forward;
            float body = _plan.BodyHeight;
            _wakeT -= dt;
            if (_wakeT <= 0f && _speed > 0.1f)
            {
                _wakeT = 0.3f;
                Ring(Surface(pos - fwd * 0.18f * Mathf.Max(1f, body)), 0.1f, 0.65f, 1f);
            }
            _beat -= dt;
            if (_beat <= 0f)
            {
                _beat = Random.Range(0.3f, 0.42f);
                Spray(Surface(pos + fwd * (0.15f + 0.2f * body)), 3, 0.7f, 0.35f, 0.03f, 0.4f);
                if (_beats++ % 3 == 0) Sfx.Play(SoundId.Splash, 0.12f, Random.Range(0.85f, 1.05f));
            }
        }

        /// <summary>Trả thân cho NavMeshAgent ngay chỗ bé đang đứng trên cỏ (không nhảy về bãi tắm như lúc tắm xong).</summary>
        private void EndFetch(IPetAvatar avatar)
        {
            _fs = FetchStage.None;
            _fBall = null;
            _controls = false;
            _inWater = false;
            avatar?.SetWater(false, 0f, 0f);
            if (_agent == null) return;
            Vector3 at = transform.position;
            if (NavMesh.SamplePosition(at, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) at = hit.position;
            else at = _plan.Entry.ToGarden();
            _agent.Warp(at);
            _agent.updatePosition = true;
            _agent.updateRotation = true;
        }

        /// <summary>Dừng ngay (Abort): nhả bóng tại chỗ, không gọi lại ToyPlayground thưởng.</summary>
        private void AbortFetch()
        {
            if (_fs == FetchStage.None) return;
            if (_fGot && _fBall != null && !_fBall.Free && !_fBall.Held) _fBall.Drop(Vector3.zero, 0f, 0.3f);
            Action<bool> done = _fDone;
            _fDone = null;
            _fs = FetchStage.None;
            _fBall = null;
            done?.Invoke(false);
        }
    }
}
