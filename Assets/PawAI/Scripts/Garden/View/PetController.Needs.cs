using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Phase 24 — bé "nói" nhu cầu khi vườn không có thanh số (luật ở <see cref="PetNeedSignals"/>, C# thuần):
    /// dáng đi theo cảm xúc (ủ rũ / lảo đảo / tung tăng / nghiêng vào khúc cua), cử chỉ + bong bóng riêng cho từng nhu cầu thấp,
    /// nước mắt / mùi hôi / dấu chân bùn, màn ăn đủ bước (đánh hơi đồ ăn → nhai 2 miếng vụn văng → liếm mép → ngồi no nê), bụi ở chân khi phi.
    /// </summary>
    public sealed partial class PetController
    {
        private PetNeedSignals _signals;
        private PetNeedFx _needFx;
        private float _lastYaw, _lean, _lastSpeed, _eatClock;
        private bool _secondBite, _mealWasHungry, _sawFood;

        /// <summary>Dáng + hiệu ứng liên tục theo nhu cầu đang thấy (cho debug / màn khác đọc).</summary>
        public NeedBody NeedBody => _signals != null ? _signals.Body : NeedBody.Calm;

        private void InitNeeds(GameObject go)
        {
            _signals = new PetNeedSignals(new NeedSignalConfig(), new SeededRandom((ulong)Random.Range(1, int.MaxValue)));
            _needFx = go.AddComponent<PetNeedFx>();
            _lastYaw = go.transform.eulerAngles.y;
        }

        /// <summary>Buồn / mệt thì lê bước, vui thì nhanh nhẹn (chỉ khi bé tự đi; bạn dắt / chơi đồ chơi thì theo bạn).</summary>
        private float NeedGait()
        {
            if (_signals == null) return 1f;
            PetActivity a = _brain.Activity;
            if (a == PetActivity.Led || a == PetActivity.Playing) return 1f;
            return _signals.Body.GaitFactor * (a == PetActivity.Habit ? 1f : Ways?.Pace ?? 1f);   // G109: bé thoăn thoắt, bé lững thững
        }

        /// <summary>Cộng dáng theo nhu cầu vào bộ mặt từ PetExpressionService.</summary>
        private void ApplyNeedLook(ref AvatarLook look, float dt)
        {
            float yaw = transform.eulerAngles.y;
            float rate = dt > 1e-4f ? Mathf.DeltaAngle(_lastYaw, yaw) / dt : 0f;
            _lastYaw = yaw;
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(rate / 200f, -1f, 1f), 1f - Mathf.Exp(-dt * 6f));
            look.Lean = _lean;
            if (_signals == null)
            {
                ApplyManner(ref look);
                return;
            }
            NeedBody b = _signals.Body;
            look.Droop = Mathf.Max(look.Droop, b.Droop);
            look.Slump = b.Slump;
            look.Bounce = b.Bounce;
            look.Sway = b.Sway;
            ApplyManner(ref look);
        }

        /// <summary>Gọi mỗi frame sau biểu cảm cũ: tính nhu cầu, cho bé diễn dấu hiệu đến lượt, cập nhật nước mắt / mùi / bùn.</summary>
        private void UpdateNeeds(float dt, bool cueThisFrame)
        {
            if (_signals == null || _needFx == null || _expr == null) return;
            PetData pet = _expr.Pet;
            PetActivity a = _brain.Activity;
            bool sleeping = a == PetActivity.Sleeping || (pet != null && pet.IsSleeping);
            bool free = !cueThisFrame && !_stroking && !_bathHeld &&
                        (a == PetActivity.Idle || a == PetActivity.Wander || a == PetActivity.MoveTo || a == PetActivity.GoingToZone);
            NeedSignal s = _signals.Update(dt, pet?.Needs, sleeping, free, IsIll);
            NeedBody b = _signals.Body;
            _needFx.SetLasting(b.Tears, b.Stink, b.MudPrints && !_bathHeld);
            if (s.IsNone) return;
            if (s.Need == NeedKind.Happy)
            {
                _needFx.Notes();
                return;
            }
            PlayNeedEmote(s.Emote);
            _needFx.Bubble((NeedIcon)(int)s.Bubble, s.Urgent);
        }

        /// <summary>Diễn 1 cử chỉ + hiệu ứng + tiếng của nó; cử chỉ ngồi / nằm thì bé đứng lại tại chỗ cho tới khi xong.</summary>
        private void PlayNeedEmote(PetEmote e)
        {
            if (e == PetEmote.None || _avatar == null) return;
            if (PetEmotes.HoldsStill(e) && !_brain.Perform(PetEmotes.Seconds(e))) return;   // đang ngủ: thôi
            _avatar.PlayEmote(e);
            switch (e)
            {
                case PetEmote.Rumble: _needFx.Rumble(); break;
                case PetEmote.Sigh: _needFx.Sigh(); break;
                case PetEmote.SadSit: PetVoicePlayer.Play(VoiceMood.Sad, 0.18f, 0.04f); break;   // rên khe khẽ
                case PetEmote.Scratch: _needFx.Scratch(Prim.Hex("#F3E6D0")); break;
                case PetEmote.ShakeOff: _needFx.ShakeDust(); break;
                case PetEmote.NodOff: PetVoicePlayer.Play(VoiceMood.Sleepy, 0.22f, 0.05f); break;
                case PetEmote.Flop: _needFx.Dust(4); Sfx.PlayVaried(SoundId.Sigh, 0.35f, 0.05f); break;
                case PetEmote.LickLips: Sfx.PlayVaried(SoundId.Swallow, 0.22f, 0.08f); break;
            }
        }

        // ---------------------------------------------------------------- màn ăn

        /// <summary>Ghi lại bé có đang đói trước bữa không (để ăn xong biết ngồi no nê hay còn thèm).</summary>
        private void NoteMeal() => _mealWasHungry = _signals != null && _signals.Body.Hunger > 0f;

        /// <summary>Đổi việc: bắt đầu ăn thì đếm nhịp nhai; ăn xong thì liếm mép / ngồi no nê.</summary>
        private void OnNeedActivityChanged(PetActivity from, PetActivity to)
        {
            if (to == PetActivity.Eating)
            {
                _eatClock = 0f;
                _secondBite = _mealPhase == MealPhase.Eating;   // bữa ăn từ từ tự diễn từng miếng
                if (!_secondBite) _needFx?.Crumbs(IsIll);
            }
            if (from == PetActivity.Eating && to != PetActivity.Eating && MealCutShort) _mealWasHungry = false;   // bị gọi đi giữa bữa: đi luôn, không ngồi no nê
            else if (from == PetActivity.Eating && to != PetActivity.Eating && _avatar != null && !_dead)
            {
                bool stillHungry = _expr?.Pet != null && _expr.Pet.Needs.Satiety < _cfg.HungryBelowSatiety;
                if (stillHungry) _avatar.PlayEmote(PetEmote.LickLips);   // vẫn thèm: liếm mép, nhìn chòi ăn tiếp
                else if (_brain.Perform(PetEmotes.Seconds(PetEmote.Content)))
                {
                    PlayNeedEmote(PetEmote.Content);   // no rồi: ngồi xuống, híp mắt, vẫy đuôi
                    _fx.Hearts(_mealWasHungry ? 3 : 1);
                    PetVoicePlayer.Play(VoiceMood.Content, 0.35f, 0.1f);
                }
                _mealWasHungry = false;
            }
        }

        /// <summary>Đang ăn: miếng thứ 2 giữa bữa.</summary>
        private void UpdateEating(float dt)
        {
            if (_brain.Activity != PetActivity.Eating) return;
            _eatClock += dt;
            if (!_secondBite && _eatClock >= _cfg.EatSeconds * 0.5f)
            {
                _secondBite = true;
                _avatar.PlayEat();
                _needFx?.Crumbs(IsIll);
            }
        }

        /// <summary>
        /// Bạn đang cầm đồ ăn kéo ngang qua (null = đã thả / bỏ): bé ngước nhìn theo; lần đầu thấy mà đang đói thì nhảy cẫng + liếm mép.
        /// </summary>
        public void SeeFood(Vector3? food)
        {
            if (!food.HasValue)
            {
                _sawFood = false;
                return;
            }
            if (_dead || _avatar == null || _brain.Activity == PetActivity.Sleeping) return;
            if (GroundDistance(food.Value) > 4.5f) return;
            _admirePoint = food.Value;
            _admireT = Mathf.Max(_admireT, 0.3f);
            if (_sawFood) return;
            _sawFood = true;
            bool hungry = _signals != null && _signals.Body.Hunger > 0f;
            if (!IsFree) return;
            _avatar.PlayHop();
            if (hungry)
            {
                _avatar.PlayEmote(PetEmote.LickLips);
                PetVoicePlayer.Play(VoiceMood.Happy, 0.35f, 0.1f);
            }
        }

        // ---------------------------------------------------------------- bụi chân

        /// <summary>Phi nhanh: thỉnh thoảng tung bụi; đang phi mà phanh gấp: 1 đám bụi.</summary>
        private void NeedDust(float speed)
        {
            if (_needFx == null || _bathHeld) return;
            if (_lastSpeed > 2.6f && speed < 0.6f) _needFx.Dust(6);
            else if (speed > 3f && Random.value < Time.deltaTime * 3f) _needFx.Dust(2);
            _lastSpeed = speed;
        }

        // ---------------------------------------------------------------- vờn bóng bằng chân

        private Vector3 _pawAt;
        private float _pawFace;

        /// <summary>Giơ chân trước khều quả bóng ở `ball` (bé quay mặt về quả bóng trong lúc khều).</summary>
        public void PawBat(Vector3 ball)
        {
            if (_dead || _avatar == null) return;
            _pawAt = ball;
            _pawFace = PetEmotes.Seconds(PetEmote.PawBat);
            _avatar.PlayEmote(PetEmote.PawBat);
            Sfx.PlayVaried(SoundId.Swish, 0.2f, 0.12f);
        }

        /// <summary>Khom người lắc mông rình quả bóng ở `ball` trước khi vồ.</summary>
        public void Stalk(Vector3 ball)
        {
            if (_dead || _avatar == null) return;
            _pawAt = ball;
            _pawFace = PetEmotes.Seconds(PetEmote.ButtWiggle);
            _avatar.PlayEmote(PetEmote.ButtWiggle);
        }

        private void UpdatePaws(float dt)
        {
            if (_pawFace <= 0f) return;
            _pawFace -= dt;
            if (IsPlaying) FaceTowards(_pawAt);
        }
    }
}
