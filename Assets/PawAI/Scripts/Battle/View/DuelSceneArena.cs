using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phần diễn của trận có sân 3D (Leo tháp GDD G63; Dat 22/12: "Cảnh trong trận leo tháp cũng phải đẹp và hiệu ứng nhiều"):
    ///  * ra trận (trong lúc màn VS + đếm 3 · 2 · 1): bé đáp xuống, đối thủ hiện ra từ khói bóng, ấn giữa sân sáng lên, máy quay lùi từ cổng ra rồi cất lên góc đánh;
    ///  * thắng: đối thủ tan thành bụi sáng chảy vào cổng, bé nhảy vồng về trước cổng, máy hạ xuống, cổng mở; thua / hòa: máy tiến lại gần, sân nguội màu;
    ///  * lên tầng: bấm "Tầng N" thì bé chạy vào cổng, máy lao theo, chớp vàng nối sang tầng sau.
    ///  * sân 1vs1 (<see cref="Court"/>, 23/12): 2 bé lần lượt nhảy vào sới, trống hội đếm 3 · 2 · 1; thắng thì bé nhảy về trước cổng làng, trống dồn, thú nhỏ reo;
    ///    ai thua thì nằm / đứng cụp tai tại chỗ (không tan biến như quái), hòa thì cả 2 cùng nhảy về đứng cạnh nhau trước cổng.
    /// Luật, thời gian đếm và điều khiển của trận không đổi.
    /// </summary>
    public sealed partial class DuelScene
    {
        private const float DropFrom = 6.5f, DropAt = 0.12f, LandAt = 0.42f, FoeDropAt = 0.56f, BrewAt = 0.5f, AppearAt = 0.98f, WakeAt = 1.35f;

        /// <summary>Thắng (giây kể từ lúc xong trận): đối thủ tan, bé bật nhảy về trước cổng, bay bao lâu.</summary>
        private const float DissolveAt = 0.55f, LeapAt = 0.62f, LeapSeconds = 0.7f, StrollAt = 0.45f;

        /// <summary>Thời gian rời sân: chạy vào cổng / tối màn thường.</summary>
        private const float RushSeconds = 0.85f, FadeSeconds = 0.26f;

        private static readonly Color GoldFlash = new Color(1f, 0.93f, 0.72f), DarkFade = new Color(0.05f, 0.035f, 0.08f);

        private TowerArena _arena;   // null = máy thiếu shader: mọi thứ như cũ
        private DuelView _shot, _from;
        private float _kick, _overT = -1f, _leaveT = -1f, _brewAcc, _endAcc, _hopT, _foePop = 1f, _endTurn;
        private bool _landed, _appeared, _woke, _leaveUp, _leapt, _foeGone, _pairHop;
        private Action _leaveThen;
        private Vector3 _foeScale = Vector3.one, _podium, _pairSide, _runFrom, _spot;

        /// <summary>Sân 1vs1 (sới hội làng), không phải tầng tháp.</summary>
        private bool Court => _arena != null && _arena.Court;

        private bool BossFloor => _opt.Tower != null && _opt.Tower.Boss;

        private bool Drawn => _session.Finished && _session.MyOutcome == BattleOutcome.Draw;

        /// <summary>Sân 1vs1 hòa, cả 2 còn đứng: cùng nhảy về trước cổng làng, đứng cạnh nhau.</summary>
        private bool Pair => Court && Drawn && Sim.Fighters[0].Alive && Sim.Fighters[1].Alive;

        /// <summary>Hết trận thì máy quay về trước cổng (thắng, hoặc hòa mà cả 2 còn đứng).</summary>
        private bool OnPodium => _session.Won || Pair;

        /// <summary>Gọi khi 2 bên + HUD đã dựng: giấu cả 2, chờ <see cref="IntroTick"/> cho ra.</summary>
        private void StageIntro()
        {
            _fx.UseArena(_arena);
            _fx.Kick = k => _kick = Mathf.Abs(k) > Mathf.Abs(_kick) ? k : _kick;
            _fx.Hidden[0] = _fx.Hidden[1] = true;
            Transform foe = FoeRoot;
            if (foe != null) _foeScale = foe.localScale;
            ShowFoe(false);
            if (_views[Me] != null) _views[Me].Offset = Vector3.up * DropFrom;
            _hud.Fade(GoldFlash, 1f);
        }

        private float FoeLoom => _mon != null ? TowerDuelCam.Loom(_mon.Height + _mon.Monster.Def.Flying) : 0f;

        private Transform FoeRoot => _views[Foe] != null ? _views[Foe].transform : _mon != null ? _mon.transform : null;

        private void ShowFoe(bool on)
        {
            if (_views[Foe] != null) _views[Foe].SetHidden(!on);
            else if (_mon != null) _mon.gameObject.SetActive(on);
        }

        /// <summary>Mỗi khung hình trong lúc giới thiệu + đếm ngược (trước khi 2 bé cử động).</summary>
        private void IntroTick(float dt)
        {
            float t = _count.Elapsed;
            _hud.Fade(GoldFlash, 1f - t / 0.45f);
            if (!_landed)
            {
                float k = Mathf.Clamp01((t - DropAt) / (LandAt - DropAt));
                if (_views[Me] != null) _views[Me].Offset = Vector3.up * (DropFrom * (1f - k * k));
                if (k >= 1f) Land(true);
            }
            if (!_appeared && Court)   // đối thủ cũng nhảy vào sới, sau mình một nhịp
            {
                float k = Mathf.Clamp01((t - FoeDropAt) / (LandAt - DropAt));
                if (_views[Foe] != null) _views[Foe].Offset = Vector3.up * (DropFrom * (1f - k * k));
                if (k > 0f) ShowFoe(true);
                if (k >= 1f) Reveal(true);
            }
            else if (!_appeared)
            {
                float k = Mathf.Clamp01((t - BrewAt) / (AppearAt - BrewAt));
                if (k > 0f) _fx.Brew(k, dt, ref _brewAcc);
                if (k >= 1f) Reveal(true);
            }
            if (!_woke && t >= WakeAt)
            {
                Wake();
                Speak(VillainCue.Enter, 2.6f, 0.1f);
            }
            PopFoe(dt);
        }

        private void Land(bool show)
        {
            _landed = true;
            _fx.Hidden[Me] = false;
            if (_views[Me] == null) return;
            _views[Me].Offset = Vector3.zero;
            if (show) _fx.LandHero(Me);
        }

        private void Reveal(bool show)
        {
            _appeared = true;
            _fx.Hidden[Foe] = false;
            ShowFoe(true);
            if (Court)
            {
                if (_views[Foe] != null) _views[Foe].Offset = Vector3.zero;
                if (!show) return;
                _fx.LandHero(Foe);
                _arena.Cheer(0.7f);
                return;
            }
            _foePop = show ? 0f : 1f;
            if (show) _fx.Appear();
        }

        private void Wake()
        {
            _woke = true;
            _fx.Wake();
        }

        /// <summary>Đối thủ bung từ nhỏ ra đúng cỡ lúc hiện hình.</summary>
        private void PopFoe(float dt)
        {
            Transform foe = FoeRoot;
            if (_foePop >= 1f || foe == null) return;
            _foePop = Mathf.Min(1f, _foePop + dt / 0.32f);
            foe.localScale = _foeScale * Mathf.LerpUnclamped(0.25f, 1f, UiPop.EaseOutBack(_foePop));
        }

        /// <summary>Tới "ĐÁNH!" (hoặc bỏ cuộc giữa chừng): chắc chắn 2 bên đã đứng trên sân, đủ cỡ.</summary>
        private void IntroOver()
        {
            if (!_landed) Land(false);
            if (!_appeared) Reveal(false);
            if (!_woke) Wake();
            _foePop = 1f;
            Transform foe = FoeRoot;
            if (foe != null) foe.localScale = _foeScale;
            _hud.Fade(GoldFlash, 0f);
            _arena.Battle(true);
        }

        // ------------------------------------------------------------------ hết trận

        /// <summary>Vừa hết trận (Pay): đổi máy quay, mở cổng / sân nguội màu.</summary>
        private void StageEnd(bool won)
        {
            IntroOver();
            _overT = 0f;
            _hopT = 1.5f;
            _from = _shot;
            _hud.EndFight();
            Speak(won ? VillainCue.Fallen : VillainCue.Won, won ? 1.45f : 3f, won ? 0.08f : 0.9f);
            Vector3 fwd = CamGroundForward();
            float aspect = Mathf.Max(0.3f, _cam.aspect), facing = Mathf.Atan2(fwd.z, fwd.x);
            if (Court)   // hết giờ / bỏ cuộc: bên thua còn đứng thì cụp tai cúi đầu
                for (int i = 0; i < 2; i++)
                    if (!Drawn && i == (won ? Foe : Me) && Sim.Fighters[i].Alive) _views[i]?.OnSad();
            if (!OnPodium)
            {
                if (!Court && Sim.Fighters[Me].Alive) _views[Me]?.OnDead();   // tháp hết giờ: bé còn máu nhưng mệt lả, nằm xuống
                _endTurn = TowerDuelCam.LoseTurn(Sim, Me, facing, aspect, out float sx, out float sy);
                _spot = new Vector3(sx, 0f, sy);
                _arena.Gloom(Drawn ? 0f : Court ? 0.55f : 1f);
                if (Drawn) _arena.Cheer();
                return;
            }
            Vector3 gate = _arena.GateAt - ArenaPos;
            DuelFighter down = Sim.Fighters[Foe];
            TowerDuelCam.Podium(Sim, gate.x, gate.z, aspect, out float x, out float y, Court && won ? new NVec2(down.X, down.Y) : (NVec2?)null);
            _podium = new Vector3(x, 0f, y);
            _endTurn = TowerDuelCam.WinTurn(facing, new NVec2(x, y), new NVec2(gate.x, gate.z));
            Vector3 ahead = (gate - _podium).normalized;
            _pairSide = new Vector3(ahead.z, 0f, -ahead.x) * TowerDuelCam.PairSide;   // bên phải khung hình
            if (Pair) _arena.Cheer();
            else if (Court) _fx.CourtVictory();
            else _fx.Victory(BossFloor);
        }

        private void EndTick(float dt)
        {
            if (_overT < 0f) return;
            _overT += dt;
            if (_overT > 0.8f) _arena.Battle(false);   // qua cú chớp hạ gục mới bật sáng lại cả sân
            HunterView me = _views[Me];
            if (_leaveT >= 0f)
            {
                LeaveTick(dt);
                return;
            }
            bool won = _session.Won, hop = (_hopT -= dt) <= 0f;
            if (hop) _hopT = UnityEngine.Random.Range(1.7f, 2.8f);
            if (Pair)
            {
                if (_cam == null) return;
                bool there = _leapt;
                Leap(me, _podium - _pairSide, LeapAt);
                Leap(_views[Foe], _podium + _pairSide, LeapAt + 0.16f);
                if (!there && _leapt) _fx.LandPodium();
                if (!hop || !_leapt) return;
                HunterView who = _views[(_pairHop = !_pairHop) ? Me : Foe];   // thay phiên nhún mừng
                if (who != null) who.Avatar.PlayHop();
                _arena.Cheer(0.6f);
                return;
            }
            if (won)
            {
                if (!Court && !_foeGone && _overT > DissolveAt)
                {
                    _foeGone = true;
                    _fx.Dissolve();
                    _fx.Hidden[Foe] = true;
                    ShowFoe(false);
                }
                bool there = _leapt;
                if (_cam != null) Leap(me, _podium, LeapAt);
                if (!_leapt) return;
                if (!there)
                {
                    _fx.LandPodium();
                    if (BossFloor) _hud.Big("THẮNG!", 1.4f);   // hạ trùm: để trùm nói câu cuối xong đã
                }
                if (hop && me != null && Sim.Fighters[Me].Alive) me.Avatar.PlayHop();
                if (hop) _arena.Cheer(0.8f);
                _fx.Celebrate(_overT, dt, ref _endAcc);
                return;
            }
            Stroll();
            if (hop && Sim.Fighters[Foe].Alive) _views[Foe]?.Avatar.PlayHop();
            if (!Drawn) _fx.Mourn(_overT, dt, ref _endAcc);
        }

        /// <summary>Thua: đối thủ bước tới đứng cạnh bé (màn dọc hẹp vẫn thấy trọn cả hai), tới nơi thì cúi nhìn bé.</summary>
        private void Stroll()
        {
            DuelFighter foe = Sim.Fighters[Foe], me = Sim.Fighters[Me];
            if (!foe.Alive) return;
            Vector3 at = new Vector3(foe.X, 0f, foe.Y), way = _spot - at;
            float far = way.magnitude, k = Mathf.Clamp01((_overT - StrollAt) / TowerDuelCam.StrollSeconds(far));
            Vector3 off = way * (k * k * (3f - 2f * k)), look = k > 0f && k < 0.85f && far > 0.4f ? way : new Vector3(me.X, 0f, me.Y) - at - off;
            if (_views[Foe] != null)
            {
                _views[Foe].Offset = off;
                _views[Foe].Look = look;
            }
            else if (_mon != null)
            {
                _mon.Offset = off;
                _mon.Look = look;
            }
        }

        /// <summary>Thắng / hòa: bé nhảy vồng từ chỗ đang đứng về `to` trước cổng, đáp xuống thì quay lại nhìn người chơi.</summary>
        private void Leap(HunterView me, Vector3 to, float from)
        {
            float k = Mathf.Clamp01((_overT - from) / LeapSeconds);
            if (k <= 0f || me == null) return;
            Vector3 way = to - (me.transform.localPosition - me.Offset), look = _cam.transform.position - me.transform.position;
            way.y = look.y = 0f;
            float far = way.magnitude, ease = k * k * (3f - 2f * k);
            me.Offset = way * ease + Vector3.up * (4f * k * (1f - k) * (0.7f + 0.17f * far));
            me.Look = k < 0.8f && far > 0.5f ? way : look;
            if (k < 1f)
            {
                me.Avatar.SetMoveSpeed(7f);
                me.Avatar.SetPose(AvatarPose.Run);
                return;
            }
            if (me == _views[Me]) _leapt = true;
        }

        /// <summary>Bấm nút trên thẻ kết quả: diễn nốt rồi mới rời sân. up = đi lên tầng kế (chạy vào cổng).</summary>
        private void Leave(bool up, Action then)
        {
            if (_leaveT >= 0f) return;
            if (_arena == null || _overT < 0f)
            {
                Exit();
                then?.Invoke();
                return;
            }
            _leaveT = 0f;
            _leaveUp = up;
            _leaveThen = then;
            _endAcc = 0f;
            if (_views[Me] != null) _runFrom = _views[Me].Offset;
            _hud.CloseResult();
            if (up) Sfx.Play(SoundId.WhooshHeavy, 0.55f);
        }

        private void LeaveTick(float dt)
        {
            _leaveT += dt;
            float k = Mathf.Clamp01(_leaveT / (_leaveUp ? RushSeconds : FadeSeconds));
            if (_leaveUp)
            {
                HunterView me = _views[Me];
                if (me != null)
                {
                    Vector3 door = _arena.GateAt - (me.transform.position - me.Offset);
                    door.y = 0f;
                    me.Look = door - _runFrom;
                    me.Offset = Vector3.Lerp(_runFrom, door, k * k * (1.4f - 0.4f * k));
                    me.Avatar.SetMoveSpeed(7f);
                    me.Avatar.SetPose(AvatarPose.Run);
                }
                _fx.Rush(k, dt, ref _endAcc);
                _hud.Fade(GoldFlash, (k - 0.55f) / 0.45f);
            }
            else _hud.Fade(DarkFade, k);
            if (k < 1f) return;
            Action go = _leaveThen;
            _leaveThen = null;
            Exit();
            go?.Invoke();
        }

        // ------------------------------------------------------------------ máy quay

        /// <summary>Đặt máy quay theo cảnh đang diễn (lúc đánh = góc 45° như trận thường), rồi chạy 1 khung hình của sân.</summary>
        private void ArenaCamera(float gap, Vector3 jitter, float dt)
        {
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            DuelView s = TowerDuelCam.Fight(gap, aspect);
            s.Dist = _dist;
            if (_overT >= 0f) s = OnPodium ? TowerDuelCam.Win(_overT, _from, aspect, _endTurn) : TowerDuelCam.Lose(_overT, _from, aspect, _endTurn, FoeLoom);
            else if (!_count.Done) s = TowerDuelCam.Intro(_count.Elapsed, _count.IntroSeconds, _count.TotalSeconds, s, aspect);
            _shot = s;

            DuelFighter me = Sim.Fighters[Me];
            Vector3 hero = _overT >= 0f && OnPodium ? _podium : new Vector3(me.X, 0f, me.Y), fwd = CamGroundForward(), gate = _arena.GateAt - ArenaPos;
            TowerDuelCam.Place(s, new NVec2(_focus.x, _focus.z), new NVec2(hero.x, hero.z), new NVec2(gate.x, gate.z), Mathf.Atan2(fwd.z, fwd.x), out NVec3 at, out NVec3 to);
            Vector3 eye = ArenaPos + new Vector3(at.X, at.Y, at.Z), focus = ArenaPos + new Vector3(to.X, to.Y, to.Z);
            Quaternion rot = Quaternion.LookRotation(focus - eye);
            float fov = s.Fov + _kick;
            if (_leaveUp && _leaveT >= 0f)   // lao theo bé vào cổng
            {
                float r = TowerDuelCam.Rush(_leaveT / RushSeconds);
                Vector3 door = _arena.GateAt + Vector3.up * 1.35f;
                rot = Quaternion.Slerp(rot, Quaternion.LookRotation(door - eye), Mathf.Clamp01(r * 2.5f));
                eye = Vector3.Lerp(eye, door - _arena.GateDir * 0.6f, r);
                fov += 16f * r;
            }
            eye.y = Mathf.Max(eye.y, ArenaPos.y + 0.35f);
            _cam.fieldOfView = fov;
            _cam.transform.SetPositionAndRotation(eye + jitter, rot);
            _kick = Mathf.MoveTowards(_kick * Mathf.Exp(-dt * 5.5f), 0f, dt * 1.5f);
            _arena.Watch = ArenaPos + (_overT < 0f ? _focus : OnPodium ? _podium : new Vector3(me.X, 0f, me.Y));
            _arena.Frame(dt);
            if (_hud.Numbers == null) return;
            Vector3 top = default, low = default;
            bool marked = _mon != null && _mon.Marked(out top, out low);
            if (marked) _hud.Numbers.KeepWorld(_cam, top, low, 30f);
            TickSpeech(dt, marked ? top.y : 0f);
            _hud.Numbers.Tick(dt, _cam);
        }
    }
}
