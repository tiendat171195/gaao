using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lễ tiến hóa ~10 giây (Dat: "hiện tại khi tiến hóa chỉ bấm vào xong hiện dialog, làm thêm hiệu ứng tiến hóa khoảng 10s, xong sau đó mới thông báo").
    /// Chạm bé trong kén → bé đứng yên giữa vòng sáng, đốm sáng xoáy tụ, nhấp nháy trắng nhanh dần, chớp trắng che kín (bé lớn ở giây 8),
    /// hiện hình mới + tia sáng bung ra; hết 10 giây mới báo EvolutionCeremonyDone để hiện thẻ "bé đã thành ...".
    /// </summary>
    public sealed partial class PetController
    {
        private readonly EvolutionCeremony _ceremony = new EvolutionCeremony();
        private EvolutionCeremonyFx _ceremonyFx;
        private EventBus _bus;
        private bool _ceremonyRevealed;

        /// <summary>Đang làm lễ tiến hóa (chạm / kéo / gọi bé đều không làm gì).</summary>
        public bool InCeremony => _ceremony.Running;

        private bool TryStartCeremony()
        {
            if (_evo == null || !_evo.IsEvolutionPending || IsIll || _dead || !_ceremony.Start()) return false;
            if (_stroking) EndStroke();
            _ceremonyRevealed = false;
            _ceremonyFx = EvolutionCeremonyFx.Attach(gameObject);
            _ceremonyFx.Begin(_evo.NextStage == EvolutionStage.Ultimate);
            _fx.SetCocoon(false);   // kén tan ra thành vòng sáng của lễ
            _brain.BeginPetting();   // đứng yên tận hưởng
            _bus?.Publish(new EvolutionCeremonyStarted());
            return true;
        }

        private void StepCeremony(float dt)
        {
            if (!_ceremony.Running) return;
            if (_brain.Activity != PetActivity.Petted) _brain.BeginPetting();   // giữ bé đứng yên suốt lễ
            CeremonyStep step = _ceremony.Tick(dt);
            _ceremonyFx?.Step(_ceremony, dt);
            if (step == CeremonyStep.Evolve)
            {
                // quả cầu trắng đang che kín bé: đổi hình lúc này (PetEvolved → quầng sáng + dáng mới)
                if (!(_evo != null && _evo.IsEvolutionPending && !IsIll && _evo.Evolve()))
                    _fx.SetCocoon(_evo != null && _evo.IsEvolutionPending);   // không lớn được (vừa ốm...): kén hiện lại
            }
            if (!_ceremonyRevealed && _ceremony.Phase == CeremonyPhase.Reveal)
            {
                _ceremonyRevealed = true;
                _avatar.PlayHop();
                _fx.Hearts(4);
                PetVoicePlayer.Play(VoiceMood.Happy, 0.6f, 0.05f);
            }
            if (step == CeremonyStep.Done) FinishCeremony();
        }

        private void FinishCeremony()
        {
            _ceremonyFx?.End();
            if (!_dead && _brain != null) _brain.EndPetting();
            _bus?.Publish(new EvolutionCeremonyDone());
        }

        /// <summary>Thôi lễ giữa chừng (vào trận, thú mất, rời vườn). Chưa tới giây 8 thì bé vẫn ở trong kén, chạm lại để làm lễ.</summary>
        private void CancelCeremony()
        {
            if (!_ceremony.Running) return;
            bool evolved = _ceremony.Evolved;
            _ceremony.Cancel();
            if (!evolved && _evo != null && _evo.IsEvolutionPending && _fx != null) _fx.SetCocoon(true);
            FinishCeremony();
        }
    }
}
