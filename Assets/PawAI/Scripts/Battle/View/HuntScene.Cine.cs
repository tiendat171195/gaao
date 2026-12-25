using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G72 — hoạt cảnh cận mặt khi tung Tuyệt chiêu / Bão nét ở Săn quái (cả kiểu cũ lẫn "Vẽ đường săn"): trận đứng yên, máy nhảy vào sát mặt bé, mắt lóe,
    /// cắt sang góc thấp bé gầm / cào, tên chiêu đập vào màn, rồi về bãi đúng lúc chiêu nổ. Mọi sự kiện của khung hình đó được GIỮ lại và phát lúc về, nên
    /// luật, sát thương, hiệu ứng trên bãi không lệch nhau. Kịch bản: <see cref="HuntCine"/>; sân khấu: <see cref="HuntCineStage"/>; chữ: <see cref="HuntCineLook"/>.
    /// Kèm "đẩy máy" ngắn cho đòn đẹp và cận cảnh lúc thắng.
    /// </summary>
    public sealed partial class HuntScene
    {
        private HuntCine _cine;
        private HuntCineStage _stage;
        private HuntCineLook _cineLook;
        private readonly List<HuntEvent> _held = new List<HuntEvent>();
        private readonly List<CueKind> _cues = new List<CueKind>();
        private BattleElement _cineEl;
        private int _cineSeen;          // bit theo CineKind: trong trận này đã quay bản trọn chưa
        private bool _cineReplay;       // đang phát lại sự kiện đã giữ: đừng mở cảnh lần nữa
        private float _punch, _winT = -1f, _tapT = 9f, _hold;
        private Vector2 _tapAt;

        /// <summary>Sự kiện này có mở hoạt cảnh không (đang chạy cảnh / trận xong từ trước thì không; chiêu này kết liễu cả trận thì vẫn quay).</summary>
        private bool OpensCine(HuntEvent e) =>
            !_cineReplay && _cine == null && _endT < 0f && !_resultShown && _cam != null && (e.Kind == HuntEventKind.Ultimate || e.Kind == HuntEventKind.StormStart);

        private void OpenCine(CineKind kind, bool brief, BattleElement el, string name)
        {
            if (_stage == null) _stage = new HuntCineStage(transform);
            if (_cineLook == null) _cineLook = new HuntCineLook(transform);
            StopDrawing();
            if (_touching)
            {
                _gestures.Cancel();
                _layer.End();
                _touching = false;
            }
            _cine = new HuntCine(kind, brief);
            _tapT = 9f;
            _cineEl = el;
            ElementPalette pal = el != BattleElement.None ? ElementPalette.Of(el) : _path ? ElementPalette.Kitten : ElementPalette.Plain;
            _hunter.OnStage(true);
            _stage.Show(_cine, _hunter, el, pal, _cam);
            string pet = _pets.Current.Name;
            _cineLook.Show(kind == CineKind.Storm ? pet : el == BattleElement.None ? pet + " · Tuyệt chiêu" : pet + " · Tuyệt chiêu hệ " + ElementSkills.ElementName(el), name.ToUpperInvariant(), pal.Main);
            _fx.Paused = true;
            _glow.TimeScale = 0f;
        }

        /// <summary>1 khung hình của hoạt cảnh. true = trận còn đứng yên (Update dừng ở đây).</summary>
        private bool RunCine(float dt)
        {
            bool frozen = _cine.Frozen;
            PointerSample p = frozen ? _input.Read() : default;
            if (TappedInCine(p, dt)) _cine.Skip();
            _cues.Clear();
            _cine.Tick(Mathf.Min(dt, 0.05f), _cues);   // máy khựng 1 nhịp thì cảnh trôi chậm lại chứ không nhảy cóc
            foreach (CueKind c in _cues) OnCue(c);
            if (_cine == null) return false;
            _cineLook.Tick(_cine);
            float seen = 1f - _cine.Bars;
            _hud.Fade(seen);
            _layer.Fade(seen);
            if (!_cine.Frozen) return false;
            _events.Clear();
            _glow.TimeScale = 0f;
            _hunter.Tick(_session.Sim.Hunter, dt);
            _stage.Tick(dt);
            return true;
        }

        /// <summary>Gõ nhẹ 1 cái (chạm rồi nhấc ngay tại chỗ) mới là bỏ qua: tay đang vẽ dở, vẽ tiếp thì cảnh vẫn chạy trọn.</summary>
        private bool TappedInCine(PointerSample p, float dt)
        {
            _tapT += dt;
            if (p.Phase == PointerPhase.Began)
            {
                _tapT = 0f;
                _tapAt = p.Position;
            }
            return p.Phase == PointerPhase.Ended && _tapT < 0.3f && (p.Position - _tapAt).sqrMagnitude < Screen.height * 0.025f * (Screen.height * 0.025f);
        }

        /// <summary>Mỗi hệ 1 dáng bung: lửa chồm lên vung 2 chân cào, nước ngửa cổ rồi thổi, ánh sáng bật vút lên, bóng tối rạp mình rồi phóng (thép: nhảy lên giậm xuống, xem mốc Act).</summary>
        private static AttackMotion PoseOf(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return AttackMotion.DoubleClaw;
                case BattleElement.Light: return AttackMotion.Pounce;
                case BattleElement.Shadow: return AttackMotion.Stalk;
                default: return AttackMotion.Breath;
            }
        }

        private void OnCue(CueKind c)
        {
            bool ult = _cine.Kind == CineKind.Ultimate;
            float cut = _cine.Cut, burst = _cine.BurstAt - cut;
            switch (c)
            {
                case CueKind.Open:
                    _hunter.Act(AttackMotion.Gaze, cut * 0.6f, cut);
                    Sfx.Play(SoundId.UltCharge, ult ? 0.6f : 0.45f, Mathf.Clamp(0.7f / _cine.BurstAt, 1f, 1.7f));   // tiếng tụ lực lên tới đỉnh đúng lúc bung
                    Sfx.Play(SoundId.WhooshSpecial, 0.4f, 0.8f);
                    break;
                case CueKind.Glint:
                    PetVoicePlayer.Play(VoiceMood.Yowl, 0.6f);
                    Sfx.Play(SoundId.Sparkle, 0.45f);
                    _stage.Cue(c);
                    break;
                case CueKind.Act:
                    if (ult && _cineEl == BattleElement.Steel) _hunter.Leap(burst);
                    else if (ult) _hunter.Act(PoseOf(_cineEl), burst, _cine.Release - _cine.BurstAt);
                    else _hunter.Act(AttackMotion.ClawSwipe, burst, 0.1f);
                    Sfx.Play(SoundId.WhooshHeavy, 0.5f, 0.8f);
                    break;
                case CueKind.Burst:
                    _stage.Cue(c);
                    Sfx.Play(SoundId.Boom, 0.6f, ult ? 0.8f : 1.1f);
                    if (ult) PlayCast(_session.Sim.UltimateDef != null ? _session.Sim.UltimateDef.Look : HuntLook.Bite);
                    else Sfx.Play(SoundId.HitCrit, 0.55f, 0.9f);
                    break;
                case CueKind.Release:
                    CloseStage();
                    _hold = ult ? 0.7f : 0f;   // máy hạ cánh ngay chỗ chiêu nổ và nán lại, khỏi trôi ngang đi tìm
                    _camFollow = WantFocus();
                    _cineReplay = true;
                    _events.Clear();
                    _events.AddRange(_held);
                    _held.Clear();
                    foreach (HuntEvent e in _events)
                    {
                        OnEvent(e);
                        _fx.OnEvent(e);
                    }
                    _cineReplay = false;
                    _slow = Mathf.Max(_slow, ult ? 0.28f : 0.1f);   // máy vút lên trong lúc chiêu nổ chậm: kịp thấy cả đàn dính đòn
                    _slowScale = 0.35f;
                    Shake(ult ? 0.16f : 0.1f);
                    break;
                case CueKind.End:
                    _cineLook.Hide();
                    _hud.Fade(1f);
                    _layer.Fade(1f);
                    _cine = null;
                    break;
            }
        }

        /// <summary>Hạ sân khấu, trả máy + bé + hiệu ứng cho trận.</summary>
        private void CloseStage()
        {
            _stage?.Hide();
            _hunter.OnStage(false);
            _fx.Paused = false;
            _glow.TimeScale = 1f;
            _cam.fieldOfView = CamFov;
        }

        /// <summary>Máy về góc chơi tới đâu (1 = thường): vừa hết cảnh thì đang ở gần bé rồi lùi vút lên; thắng trận thì tiến lại gần bé.</summary>
        private float CineHome()
        {
            float home = _cine != null ? _cine.Home : 1f;
            return Mathf.Min(home, _winT >= 0f ? 1f - 0.72f * Mathf.SmoothStep(0f, 1f, _winT / 1.1f) : 1f);
        }

        /// <summary>Đẩy máy tới 1 cái rồi trả về: đòn đẹp có "lực" (đang vẽ thì thôi, nét khỏi trôi khỏi ngón tay).</summary>
        private void Punch(float k)
        {
            if (!_drawing) _punch = Mathf.Max(_punch, k);
        }

        /// <summary>Bảng DEV: xem thử cảnh của 1 hệ ngay trên bé đang săn (không đổi gì trong trận).</summary>
        public void PlayCineForDebug(CineKind kind, BattleElement el)
        {
            if (_cine != null || _session == null || _session.Finished || _cam == null) return;
            OpenCine(kind, false, el, kind == CineKind.Storm ? "Bão nét!" : _session.Sim.UltimateDef != null && el == _session.Sim.Kit.Element ? _session.Sim.UltimateDef.Name : "Tuyệt chiêu");
        }
    }
}
