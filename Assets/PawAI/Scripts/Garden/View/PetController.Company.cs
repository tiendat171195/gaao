using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// G116 · Bé chơi với khách ngay trong vườn nhà: trong lúc chơi, chỗ đứng + cử chỉ của bé do buổi chơi chung dẫn (YardHost qua <see cref="PlayActor.Wrap"/>), bộ não coi như
    /// đang làm 1 tập tính. Bạn gọi bé, cho ăn, vuốt ve... thì bé thôi chơi, làm theo bạn ngay như mọi tập tính khác.
    /// </summary>
    public sealed partial class PetController
    {
        private HabitPlan _company;
        private Action _companyOver;

        /// <summary>Đang chơi với khách.</summary>
        public bool InCompany => _company != null;

        /// <summary>Lúc này rủ bé chơi với khách được không (đang ngủ, ăn, tắm, ốm, làm việc bạn nhờ... thì không).</summary>
        public bool CanJoinGuests => !_dead && enabled && gameObject.activeSelf && _company == null && !InCeremony && !_bathHeld && !_stroking && !IsIll && _agent != null && _agent.isOnNavMesh &&
                                     (IsFree || IsResting || Habit != null && Habit.Order == null && HabitService.YieldsToOrder(Habit.Kind));

        /// <summary>Bắt đầu chơi với khách. `over` gọi 1 lần khi bé bỏ dở vì bạn gọi đi việc khác (tự gọi <see cref="EndCompany"/> thì không gọi lại).</summary>
        public bool BeginCompany(float seconds, Action over)
        {
            if (!CanJoinGuests) return false;
            var plan = new HabitPlan { Kind = HabitKind.Company, Seconds = seconds };
            if (!BeginHabit(plan)) return false;
            _company = plan;
            _companyOver = over;
            _agent.isStopped = true;
            _agent.ResetPath();
            _sentTarget = NoTarget;
            _agent.updatePosition = false;
            _agent.updateRotation = false;
            _perched = false;
            _perchWorld = Vector3.zero;
            _avatar.SetPerch(Vector3.zero);
            if (_col != null) _col.center = ColCenter;
            return true;
        }

        /// <summary>Buổi chơi xong: bé lại tự sống như thường từ đúng chỗ đang đứng.</summary>
        public void EndCompany()
        {
            if (_company == null) return;
            _companyOver = null;
            bool still = _brain.Habit == _company;
            LeaveCompany();
            if (still) _brain.EndHabit();
        }

        private void LeaveCompany()
        {
            if (_company == null) return;
            _company = null;
            if (_agent != null)
            {
                _agent.updatePosition = true;
                _agent.updateRotation = true;
                if (_agent.isOnNavMesh) _agent.Warp(transform.position);
            }
            _sentTarget = NoTarget;
            if (_avatar != null)
            {
                _avatar.SetPetted(0f);
                if (_avatar is SpeciesAvatar a)
                {
                    a.SetProwl(0f);
                    a.SetHeld(sit: 0f, belly: 0f);
                }
            }
            Action over = _companyOver;
            _companyOver = null;
            over?.Invoke();
        }

        /// <summary>Mỗi khung hình lúc đang chơi với khách. false = vừa thôi chơi (bạn gọi bé), chạy tiếp như thường.</summary>
        private bool StepCompany(float dt)
        {
            if (_company == null) return false;
            if (_brain.Activity != PetActivity.Habit || _brain.Habit != _company)
            {
                LeaveCompany();
                return false;
            }
            _agent.nextPosition = transform.position;
            _bath?.Step(dt, PetActivity.Habit, _avatar, _dna);   // mưa vẫn làm ướt lông, lông ướt vẫn khô dần
            if (_evo != null) _avatar.SetGrowth(_evo.Look);
            _lastActivity = PetActivity.Habit;
            return true;
        }

        /// <summary>Dáng của bé lúc chơi vẫn giữ đúng bộ lông đang có: bẩn, ướt.</summary>
        internal AvatarLook Dress(AvatarLook look)
        {
            if (_expr != null) look.Dirt = _expr.Current.Dirt;
            if (_bath == null) return look;
            look.Wet = _bath.Wet;
            look.WetLine = _bath.WetLine;
            look.RainWet = _bath.RainWet;
            return look;
        }

        /// <summary>Chạm bé lúc đang chơi: bé vui, vẫn chơi tiếp.</summary>
        private bool TapInCompany()
        {
            if (_company == null) return false;
            Sfx.Play(SoundId.PatSoft, 0.5f);
            _fx.Hearts(1);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.4f, 0.05f);
            return true;
        }
    }
}
