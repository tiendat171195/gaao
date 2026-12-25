using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé xem pháo hoa / đèn trời mua ở quầy (Dat 18/12: "bé chiêm ngưỡng pháo hoa hoặc sợ núp sau cây hoặc chui vào góc, bụi cây").
    /// Luật chọn phản ứng (gan dạ, tính cách, đã xem mấy lần) ở <c>ShowRules</c> (Economy); ở đây chỉ diễn:
    /// <list type="bullet">
    /// <item>ShowWatch: tới chỗ ngồi cạnh hộp pháo (SkyStage.PetSpot, 26/12), ngồi ngẩng nhìn, mỗi tiếng nổ nhún lên reo, hết thì vẫy đuôi.</item>
    /// <item>ShowPeekTree: chạy ra núp sau gốc cây gần nhất (phía khuất hộp pháo), khom thấp ló nhìn; nổ to thì rụt lại, giật tai.</item>
    /// <item>ShowHideBush: lao vào bụi cây gần nhất nằm im, bụi run theo từng tiếng nổ; hết nổ mới rón rén chui ra.</item>
    /// <item>ShowHideCorner: chạy vào góc ổ ngủ (mái hiên chòi), quay lưng lại, co rúm; hết nổ đứng dậy liếm lông cho bình tĩnh.</item>
    /// </list>
    /// </summary>
    public sealed partial class GardenHabits
    {
        private ToyShowView _show;
        private int _bangSeen;

        /// <summary>Có bụi cây trong tầm chạy của bé (ShopService hỏi trước khi chọn phản ứng "chui bụi").</summary>
        public bool BushNearPet()
        {
            PetController pc = _pet?.Invoke();
            GardenBushes gb = Bushes?.Invoke();
            return pc != null && gb != null && gb.Nearest(pc.transform.position, 14f) >= 0;
        }

        /// <summary>
        /// Đặt hộp pháo hoa / đèn trời ở sân khấu giữa vườn (<see cref="SkyStage"/>) rồi cho bé phản ứng `reaction`. wish = điều ước ghi trên đèn.
        /// Trả màn diễn (null = không có bé trong vườn). Bé đang ngủ / bận thì pháo vẫn bắn, chỉ là bé không phản ứng.
        /// </summary>
        public ToyShowView PlayShow(ShopGood good, int rockets, HabitKind reaction, string wish = "")
        {
            PetController pc = _pet?.Invoke();
            if (pc == null) return null;
            StopShow();
            Vector3 at = SkyStage.Spot.ToGarden();
            ToyShowView show = ToyShowView.Play(transform, good, at, rockets, wish);
            _show = show;
            _bangSeen = 0;
            if (HabitService.IsShowReaction(reaction) && _pets != null && _pets.HasPet)
            {
                float secs = Mathf.Clamp(show.Seconds + 7f, 10f, HabitService.ShowSeconds + 4f);
                pc.BeginHabit(new HabitPlan { Kind = reaction, Seconds = secs, Voice = HabitService.VoiceOf(reaction) });
            }
            return show;
        }

        /// <summary>Đang có màn pháo hoa / đèn trời (null = không).</summary>
        public ToyShowView Show => _show != null && !_show.Finished ? _show : null;

        /// <summary>Dẹp màn đang diễn (bắn hộp mới, vào trận, đi dạo).</summary>
        public void StopShow()
        {
            if (_show != null) Destroy(_show.gameObject);
            _show = null;
        }

        private Vector3 ShowAt(Vector3 pos) => _show != null ? _show.At : pos + Vector3.forward * 3f;

        private bool ShowOver => _show == null || _show.Finished;

        private void BeginShow(HabitPlan plan, Vector3 pos)
        {
            Vector3 at = ShowAt(pos);
            Vector3 away = Flat(pos - at);
            if (away.sqrMagnitude < 0.01f) away = Vector3.back;
            away.Normalize();
            _bangSeen = _show != null ? _show.Bangs : 0;
            switch (plan.Kind)
            {
                case HabitKind.ShowPeekTree:
                    PickTree(pos);
                    if (Vector3.Distance(Flat(_tree), Flat(pos)) > 14f) goto case HabitKind.ShowHideCorner;   // không có cây gần
                    Vector3 behind = Flat(_tree - at);
                    if (behind.sqrMagnitude < 0.01f) behind = away;
                    _goal = _tree + behind.normalized * (0.85f * _treeScale);   // phía khuất hộp pháo
                    _goal.y = 0f;
                    break;
                case HabitKind.ShowHideBush:
                {
                    GardenBushes bushes = Bushes?.Invoke();
                    _bush = bushes != null ? bushes.Nearest(pos, 14f) : -1;
                    if (_bush < 0) goto case HabitKind.ShowHideCorner;   // không có bụi gần: trốn vào góc
                    var spot = bushes.Spots[_bush];
                    _goal = new Vector3(spot.Front.X, 0f, spot.Front.Y);
                    _anchor = new Vector3(spot.Pos.X, spot.Pos.Y, spot.Pos.Z);
                    break;
                }
                case HabitKind.ShowHideCorner:
                    plan.Kind = HabitKind.ShowHideCorner;
                    _goal = new Vector3(GardenSpots.BedShelter.X, 0f, GardenSpots.BedShelter.Y);
                    if (Vector3.Distance(_goal, at) < 3f) _goal = PointNear(pos + away * 5f, 0f, 1.5f);   // ổ ngủ ngay cạnh hộp pháo: chạy xa ra
                    break;
                default:   // ShowWatch: ngồi cạnh hộp pháo, quay lưng về máy quay
                    _goal = (_show != null && _show.IsLantern ? SkyStage.LanternPetSpot : SkyStage.PetSpot).ToWorld();
                    break;
            }
        }

        private void ShowReact(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            Vector3 at = ShowAt(pos);
            Vector3 sky = _show != null ? _show.LookAt : at + Vector3.up * 5f;   // dõi theo quả đang bay / chiếc đèn
            bool bang = _show != null && _show.Bangs > _bangSeen;
            float loud = bang ? _show.LastBang : 0f;
            if (bang) _bangSeen = _show.Bangs;
            bool scared = _plan.Kind != HabitKind.ShowWatch;
            if (_phase == 0)   // tới chỗ xem / chỗ núp: sợ thì chạy thục mạng
            {
                if (scared) sa?.SetProwl(0.35f);
                pc.HabitMove(_goal, scared || pc.GroundDistance(_goal) > 3f, scared ? 1.25f : 1.15f);   // ở xa thì chạy lại cho kịp quả đầu
                if (bang && scared) Voice(VoiceMood.Surprise);
                if (pc.GroundDistance(_goal) < 0.3f || _phaseT > (scared ? 8f : 11f))
                {
                    Phase(1);
                    _count = 0;
                    if (_plan.Kind == HabitKind.ShowWatch) Idle(pc, IdleAct.Sit, 2f);
                }
                return;
            }
            switch (_plan.Kind)
            {
                case HabitKind.ShowWatch:
                    if (_phase == 1)
                    {
                        pc.HabitHold(sky);
                        if (bang && loud > 0f)   // mỗi tiếng nổ: nhún lên reo, lấp lánh vui
                        {
                            _count++;
                            if (_count % 2 == 1) pc.Avatar?.PlayHop();
                            if (_count % 3 == 1) Voice(VoiceMood.Happy);
                            _g.Burst(pos + Vector3.up * 0.7f, new Color(2.2f, 1.9f, 1.1f), 5, 1.2f, 0.04f, 0.35f, null, 0f, 2f);
                        }
                        if (ShowOver && _phaseT > 1.5f)
                        {
                            Phase(9);
                            Voice(VoiceMood.Content);
                            Idle(pc, IdleAct.TailFlick, 1.6f);
                        }
                    }
                    else
                    {
                        pc.HabitHold();
                        if (_phaseT > 2f) Done(pc);
                    }
                    break;
                case HabitKind.ShowPeekTree:
                    if (_phase == 1)
                    {
                        pc.HabitHold(at);
                        _swept = Mathf.MoveTowards(_swept, 0.55f, dt * 0.8f);   // khom thấp ló đầu nhìn
                        if (bang)   // nổ: rụt lại, giật tai
                        {
                            _swept = 1f;
                            Idle(pc, IdleAct.EarTwitch, 0.8f);
                            if (loud >= 1f) Voice(VoiceMood.Surprise);
                        }
                        sa?.SetProwl(_swept);
                        if (ShowOver && _phaseT > 1.5f)
                        {
                            Phase(9);
                            sa?.SetProwl(0f);
                            pc.HabitMove(_goal + Flat(at - _goal).normalized * 0.8f, false, 0.7f);   // bước ra ngó xem hết chưa
                            Voice(VoiceMood.Ask);
                        }
                    }
                    else
                    {
                        if (_phaseT > 1.2f) pc.HabitHold(at);
                        if (_phaseT > 1.3f && _phaseT - dt <= 1.3f) Idle(pc, IdleAct.Groom, 1.4f);
                        if (_phaseT > 3f) Done(pc);
                    }
                    break;
                case HabitKind.ShowHideBush:
                {
                    GardenBushes bushes = _boundBushes;
                    if (bushes == null || _bush < 0) { Done(pc); return; }
                    var spot = bushes.Spots[_bush];
                    Vector3 center = new Vector3(_anchor.x, 0f, _anchor.z);
                    if (_phase == 1)   // lách vào giữa bụi
                    {
                        sa?.SetProwl(0.95f);
                        pc.HabitMove(center + Flat(_goal - center).normalized * 0.12f, false, 0.7f);
                        if (pc.GroundDistance(center) < spot.Radius * 0.35f || _phaseT > 4f)
                        {
                            Phase(2);
                            bushes.Rustle(_bush, 0.8f, 3);
                        }
                    }
                    else if (_phase == 2)   // nằm im, bụi run theo tiếng nổ
                    {
                        pc.HabitHold(_goal);
                        sa?.SetProwl(1f);
                        if (bang) bushes.Rustle(_bush, 0.4f + loud * 0.4f, loud >= 1f ? 2 : 1, true);
                        if (ShowOver && _phaseT > 2f)
                        {
                            Phase(3);
                            sa?.SetProwl(0.5f);
                            bushes.Rustle(_bush, 0.7f, 3);
                            pc.HabitMove(_goal + Flat(_goal - center).normalized * 0.5f, false, 0.6f);   // rón rén chui ra
                            Voice(VoiceMood.Ask);
                        }
                    }
                    else
                    {
                        if (_phaseT > 1f)
                        {
                            sa?.SetProwl(0f);
                            pc.HabitHold();
                        }
                        if (_phaseT > 1.1f && _phaseT - dt <= 1.1f) Idle(pc, IdleAct.ScanAround, 1.2f);
                        if (_phaseT > 2.8f) Done(pc);
                    }
                    break;
                }
                default:   // ShowHideCorner
                    if (_phase == 1)
                    {
                        pc.HabitHold(pos + Flat(pos - at));   // quay lưng về phía tiếng nổ
                        sa?.SetProwl(1f);
                        if (bang)
                        {
                            Idle(pc, IdleAct.EarTwitch, 0.8f);
                            if (Random.value < 0.4f) Voice(VoiceMood.Sad);
                        }
                        if (ShowOver && _phaseT > 2f)
                        {
                            Phase(9);
                            sa?.SetProwl(0f);
                            Idle(pc, IdleAct.Groom, 1.8f);   // liếm lông cho bình tĩnh lại
                        }
                    }
                    else
                    {
                        pc.HabitHold();
                        if (_phaseT > 2.4f)
                        {
                            Voice(VoiceMood.Content);
                            Done(pc);
                        }
                    }
                    break;
            }
        }
    }
}
