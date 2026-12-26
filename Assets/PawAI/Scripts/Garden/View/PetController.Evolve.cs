using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Lễ tiến hóa ~10 giây (Dat: "hiện tại khi tiến hóa chỉ bấm vào xong hiện dialog, làm thêm hiệu ứng tiến hóa khoảng 10s, xong sau đó mới thông báo").
    /// Chạm bé đang có vòng sáng chờ → bé đứng yên giữa vòng phép, lụa sáng cuốn quanh, hoa ánh sáng khép kín (bé lớn ở giây 8), hoa nở, hiện hình mới;
    /// hết 10 giây mới báo EvolutionCeremonyDone để hiện thẻ "bé đã thành ...".
    /// </summary>
    public sealed partial class PetController
    {
        private readonly EvolutionCeremony _ceremony = new EvolutionCeremony();
        private EvolutionCeremonyFx _ceremonyFx;
        private EventBus _bus;
        private bool _ceremonyRevealed;

        /// <summary>Đang làm lễ tiến hóa (chạm / kéo / gọi bé đều không làm gì).</summary>
        public bool InCeremony => _ceremony.Running;

        private EvolutionReadyFx _ready;

        /// <summary>Vòng sáng "đủ lớn rồi, chạm bé" bật / tắt. Sắp có hệ thì vòng màu trung tính, không để lộ hệ bé đang nghiêng về (Dat 26/12: "Giấu đi").</summary>
        private void ShowReady(bool on)
        {
            _ready = EvolutionReadyFx.Attach(gameObject);
            _ready.Set(on && !InCeremony, _evo != null && _evo.NextStage == EvolutionStage.Adult ? AdultForm.None : NextForm);
        }

        /// <summary>Hệ của bé sau lần lớn tới: lên Adult thì theo hướng đang nghiêng, lên Ultimate thì hệ đang có, còn nhỏ thì chưa có hệ.</summary>
        private AdultForm NextForm =>
            _evo == null ? AdultForm.None
            : _evo.NextStage == EvolutionStage.Adult ? _evo.NextElement
            : _evo.NextStage == EvolutionStage.Ultimate ? _evo.Form
            : AdultForm.None;

        /// <summary>
        /// Hỏi trước khi bé lớn (SceneFlow nối: thẻ chọn hệ, GDD G89). Trả true = đã mở thẻ hỏi, chưa làm lễ; trả lời xong thì gọi <see cref="StartGrowing"/>. Chung cho mọi bé (bé mới nở vẫn hỏi).
        /// </summary>
        public static System.Func<bool> AskBeforeGrowing;

        private bool AskedFirst() =>
            _evo != null && _evo.IsEvolutionPending && !IsIll && !_dead && !_ceremony.Running && AskBeforeGrowing != null && AskBeforeGrowing();

        /// <summary>Làm lễ ngay, không hỏi nữa. false = lúc này không làm được (bé vừa ốm, vừa mất...).</summary>
        public bool StartGrowing() => TryStartCeremony();

        private bool TryStartCeremony()
        {
            if (_evo == null || !_evo.IsEvolutionPending || IsIll || _dead || !_ceremony.Start()) return false;
            if (_stroking) EndStroke();
            _ceremonyRevealed = false;
            _ceremonyFx = EvolutionCeremonyFx.Attach(gameObject);
            ShowReady(false);   // vòng chờ nhường chỗ cho vòng phép của lễ
            _ceremonyFx.Begin(_evo.NextStage == EvolutionStage.Ultimate, NextForm);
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
                // sáng lóa đang che bé: đổi hình lúc này (PetEvolved → dáng mới). Không lớn được (vừa ốm...): hết lễ vòng sáng chờ hiện lại
                if (_evo != null && _evo.IsEvolutionPending && !IsIll) _evo.Evolve();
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
            _evo?.ClearChoice();   // lễ bị bỏ dở: hỏi lại từ đầu, đá còn nguyên
            ShowReady(!_dead && _evo != null && _evo.IsEvolutionPending);
            if (!_dead && _brain != null) _brain.EndPetting();
            _bus?.Publish(new EvolutionCeremonyDone());
        }

        /// <summary>Thôi lễ giữa chừng (vào trận, thú mất, rời vườn). Chưa tới giây 8 thì vòng sáng chờ hiện lại, chạm bé để làm lễ lại.</summary>
        private void CancelCeremony()
        {
            if (!_ceremony.Running) return;
            _ceremony.Cancel();
            FinishCeremony();
        }
    }
}
