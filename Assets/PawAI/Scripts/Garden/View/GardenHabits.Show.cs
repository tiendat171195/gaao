using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Bé diễn theo kịch bản pháo hoa / đèn trời (2/1; 21 kịch bản ở <see cref="ShowScripts"/>, mỗi món một bộ). Ở đây chỉ diễn: chạy tới chỗ của nhịp, giữ dáng,
    /// làm động tác, phản xạ với tiếng nổ. Máy quay cũng đọc <see cref="ShowRunner"/> đó qua <see cref="ShowDirector"/> (GardenScene.PlaySkyShow).
    /// Hộp pháo chờ bé vào chỗ mở màn rồi mới châm ngòi. Bé bị gọi đi giữa chừng thì pháo và máy quay vẫn chạy tới hết kịch bản.
    /// </summary>
    public sealed partial class GardenHabits
    {
        private ToyShowView _show;
        private ShowRunner _run;
        private ShowDirector _director;
        private ShowPlaces _places;
        private Vector3 _lanternAt;
        private float _petTall = 0.6f, _bangT, _shotAt, _showT;
        private int _bangSeen, _actSeen, _showBush = -1, _lap, _showBang;
        private bool _showLantern;
        private NVec2 _showFrom;
        private Vector3 _spotAt;
        private static readonly List<string> Recent = new List<string>();

        /// <summary>Bảng DEV: ép diễn đúng kịch bản này (Id). null = tự chọn.</summary>
        public static string ForceScript { get; set; }

        /// <summary>Có bụi cây trong tầm chạy của bé (ShopService hỏi trước khi chọn phản ứng "chui bụi").</summary>
        public bool BushNearPet()
        {
            PetController pc = _pet?.Invoke();
            GardenBushes gb = Bushes?.Invoke();
            return pc != null && gb != null && gb.Nearest(pc.transform.position, 14f) >= 0;
        }

        /// <summary>
        /// Đặt hộp pháo hoa / đèn trời ở sân khấu giữa vườn (<see cref="SkyStage"/>), chọn kịch bản theo phản ứng `reaction` + tính cách, rồi cho bé diễn.
        /// wish = điều ước ghi trên đèn. Trả kịch bản (null = không có bé trong vườn).
        /// </summary>
        public ShowScript PlayShow(ShopGood good, int rockets, HabitKind reaction, string wish = "")
        {
            PetController pc = _pet?.Invoke();
            if (pc == null) return null;
            StopShow();
            Personality who = _pets?.Current?.Hidden != null ? _pets.Current.Hidden.Personality : Personality.Calm;
            ShowScript script = ShowScripts.Find(ForceScript);
            if (script == null || !script.Plays(good)) script = ShowScripts.Pick(good, reaction, who, Recent, Random.value);
            if (script == null) return null;
            Recent.Remove(script.Id);
            Recent.Add(script.Id);
            if (Recent.Count > 9) Recent.RemoveAt(0);

            ToyShowView show = ToyShowView.Play(transform, good, SkyStage.Spot.ToGarden(), rockets, wish, true);
            _show = show;
            _showLantern = show.IsLantern;
            _bangSeen = _showBang = _lap = 0;
            _shotAt = _showT = 0f;
            _places = new ShowPlaces(_layout, TreeSpots?.Invoke(), Bushes?.Invoke()?.Spots);
            _showFrom = pc.transform.position.ToGround();
            _showBush = _places.NearestBush(_showFrom);
            _petTall = Sa(pc) is SpeciesAvatar sa ? Mathf.Clamp(sa.HeadTop.y - pc.transform.position.y, 0.3f, 1.8f) : 0.6f;
            _run = new ShowRunner(script);
            _director = new ShowDirector(_places, GardenGround.Height);
            _actSeen = 0;
            _spotAt = pc.transform.position;
            if (_pets != null && _pets.HasPet)
                pc.BeginHabit(new HabitPlan { Kind = script.Reaction, Seconds = show.Seconds + 24f, Voice = VoiceMood.Ask });
            return script;
        }

        /// <summary>Đang có màn pháo hoa / đèn trời, trời còn sẩm (null = không).</summary>
        public ToyShowView Show => _show != null && !_show.Finished ? _show : null;

        /// <summary>Kịch bản còn đang chạy (kể cả đoạn kết sau quả cuối): máy quay do đạo diễn cầm, chạm là đổi góc.</summary>
        public bool InShow => _run != null && !_run.Over;

        /// <summary>Đạo diễn máy quay của màn này.</summary>
        public ShowDirector Director => InShow ? _director : null;

        /// <summary>Dẹp màn đang diễn (bắn hộp mới, vào trận, đi dạo).</summary>
        public void StopShow()
        {
            if (_show != null) Destroy(_show.gameObject);
            _show = null;
            _run = null;
            _director = null;
        }

        /// <summary>Khung hình máy quay ở giây `t` của cảnh quay (GardenCamera gọi mỗi khung).</summary>
        public SkyPose ShowShot(float t, float aspect)
        {
            float dt = Mathf.Max(0f, t - _shotAt);
            _shotAt = t;
            PetController pc = _pet?.Invoke();
            Vector3 pet = pc != null ? pc.transform.position : _spotAt;
            float face = float.NaN;
            if (_run != null && _run.Acting.Look != ShowLook.You)
            {
                bool near = _run.Arrived || Flat(_spotAt - pet).sqrMagnitude < 6.25f;   // sắp tới nơi: đặt máy sẵn theo hướng bé sẽ quay mặt, khỏi phải vòng theo
                Vector3 to = near ? FaceTo(_run.Acting, _run.Arrived ? pet : _spotAt) - (_run.Arrived ? pet : _spotAt) : _spotAt - pet;
                if (Flat(to).sqrMagnitude > 0.04f) face = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            var f = new ShowFrame
            {
                Pet = pet.ToNumerics(), Goal = _spotAt.ToNumerics(), PetYaw = pc != null ? pc.transform.eulerAngles.y : SkyStage.Yaw, PetTall = _petTall, FaceYaw = face,
                Lantern = _lanternAt.ToNumerics(), IsLantern = _showLantern, T = _showT, Aspect = aspect,
            };
            return _director != null ? _director.Step(dt, _run.Cam, _run.CamSerial, f) : SkyStage.Fireworks(0f, aspect);
        }

        /// <summary>Mỗi khung: kịch bản tiến lên, hộp pháo châm ngòi khi bé vào chỗ. Chạy cả khi bé đã bỏ đi.</summary>
        private void TickShow(PetController pc, float dt)
        {
            if (_run == null || _run.Over) return;
            if (_show != null)
            {
                _lanternAt = _show.IsLantern ? _show.LanternAt : _show.At;
                _showBang = _show.Bangs;
                _showT = _show.T;
            }
            bool acting = pc != null && _plan != null && HabitService.IsShowReaction(_plan.Kind);
            bool there = !acting || (_actSeen == _run.ActSerial && pc.GroundDistance(_spotAt) < 0.32f);
            _run.Step(dt, _showBang, _show == null || _show.Finished, there);
            if (_run.Ready && _show != null) _show.Light();
        }

        private void BeginShow(HabitPlan plan, Vector3 pos)
        {
            _actSeen = 0;
            if (_run == null || _run.Over) plan.Seconds = 0.1f;   // bảng DEV / file cũ gọi mà không có màn diễn nào: thôi
        }

        private Vector3 SpotOf(ShowBeat b, Vector3 pos)
        {
            if (b.Go == ShowSpot.Lap) return ShowPlaces.Lap(_lap).ToGarden();
            if (b.Go == ShowSpot.Stay) return pos;
            return _places.At(b.Go, _showFrom, _petTall, Mathf.Max(1, _showBang), _showBush, _showLantern, _lanternAt.ToGround()).ToGarden();
        }

        private void ShowReact(PetController pc, SpeciesAvatar sa, Vector3 pos, float dt)
        {
            if (_run == null || _run.Over) { Done(pc); return; }
            ShowBeat b = _run.Acting;
            bool fresh = _actSeen != _run.ActSerial;
            if (fresh)
            {
                _actSeen = _run.ActSerial;
                _spotAt = SpotOf(b, pos);
                if (b.Say.HasValue) Voice(b.Say.Value);
                if (b.Go == ShowSpot.Bush || b.Go == ShowSpot.BushMouth) _boundBushes?.Rustle(_showBush, 0.8f, 3);
                if (b.Act != ShowAct.None) Act(pc, b.Act, pos);
            }
            else if (b.Go == ShowSpot.UnderLantern) _spotAt = SpotOf(b, pos);
            bool bang = _showBang > _bangSeen;
            _bangSeen = _showBang;
            float loud = _show != null ? _show.LastBang : 0f;

            bool moving = b.Go != ShowSpot.Stay && pc.GroundDistance(_spotAt) > (b.Go == ShowSpot.UnderLantern ? 0.45f : 0.25f) && (b.Go == ShowSpot.Lap || b.Go == ShowSpot.UnderLantern || !_run.Arrived);
            if (b.Go == ShowSpot.Lap && !moving)   // tới 1 điểm trên vòng thì nhắm điểm kế: chạy liền một mạch
            {
                _lap++;
                _spotAt = ShowPlaces.Lap(_lap).ToGarden();
                moving = true;
            }
            bool low = b.Pose == ShowPose.Crouch || b.Pose == ShowPose.Cower;
            pc.HabitSit = !moving && b.Pose == ShowPose.Sit && b.Act != ShowAct.Hop && b.Act != ShowAct.Leap;
            pc.HabitBelly = !moving && b.Pose == ShowPose.Belly ? 1f : 0f;
            pc.HabitLook = EyesOn(b, pos);
            _bangT = bang && b.OnBang == ShowBang.Flinch ? 0.7f : Mathf.Max(0f, _bangT - dt);
            float prowl = moving ? (low && b.Run ? 0.35f : low ? 0.6f : 0f) : b.Pose == ShowPose.Cower ? 1f : b.Pose == ShowPose.Crouch ? (_bangT > 0f ? 1f : 0.55f) : 0f;
            sa?.SetProwl(prowl);
            if (moving)
            {
                // nhịp đầu mà bé đang ở xa: chạy cho nhanh, đừng để bạn chờ
                bool run = b.Run || (_run.Index == 0 && pc.GroundDistance(_spotAt) > 2.5f);
                pc.HabitMove(_spotAt, run, b.Run ? b.Speed : run ? 1.25f : 1f);
                return;
            }
            pc.HabitHold(FaceTo(b, pos));
            if (bang && b.OnBang != ShowBang.None) OnBang(pc, b.OnBang, pos, loud);
        }

        private Vector3? EyesOn(ShowBeat b, Vector3 pos)
        {
            switch (b.Look)
            {
                case ShowLook.Sky: return _show != null ? _show.LookAt : (Vector3?)null;   // dõi theo quả đang bay / chiếc đèn
                case ShowLook.Box: return _show != null ? _show.At + Vector3.up * 0.3f : (Vector3?)null;
                case ShowLook.You: return Camera.main != null ? Camera.main.transform.position : (Vector3?)null;
                default: return null;
            }
        }

        private Vector3 FaceTo(ShowBeat b, Vector3 pos)
        {
            Vector3 box = SkyStage.Spot.ToGarden();
            switch (b.Look)
            {
                case ShowLook.Box: return box;
                case ShowLook.Away: return pos + Flat(pos - box).normalized * 3f;
                case ShowLook.You: return Camera.main != null ? Camera.main.transform.position : box;
                default: return _showLantern ? _lanternAt : (SkyStage.Spot + SkyStage.Away * SkyStage.BurstAway).ToGarden();
            }
        }

        private void Act(PetController pc, ShowAct act, Vector3 pos)
        {
            SpeciesAvatar sa = Sa(pc);
            switch (act)
            {
                case ShowAct.Sniff: Idle(pc, IdleAct.Sniff, 1.1f); break;
                case ShowAct.Hop: pc.Avatar.PlayHop(); break;
                case ShowAct.Leap: pc.Pounce(); break;
                case ShowAct.Spin: pc.Avatar.PlayHop(); break;
                case ShowAct.PawWave: sa?.PlayEmote(PetEmote.PawBat, 0.6f); break;
                case ShowAct.Wiggle: sa?.PlayEmote(PetEmote.ButtWiggle); break;
                case ShowAct.Groom: Idle(pc, IdleAct.Groom, 2f); break;
                case ShowAct.Stretch: Idle(pc, IdleAct.Stretch, 2f); break;
                case ShowAct.Yawn: pc.Avatar.PlayYawn(); break;
                case ShowAct.Scan: Idle(pc, IdleAct.ScanAround, 1.2f); break;
                case ShowAct.TailFlick: Idle(pc, IdleAct.TailFlick, 2f); break;
                case ShowAct.ShakeOff: sa?.PlayEmote(PetEmote.ShakeOff); break;
                case ShowAct.Sigh: sa?.PlayEmote(PetEmote.Sigh); break;
                case ShowAct.Howl: Idle(pc, IdleAct.Howl, 1.8f); break;
                case ShowAct.Flop: sa?.PlayEmote(PetEmote.Flop); break;
            }
        }

        private void OnBang(PetController pc, ShowBang kind, Vector3 pos, float loud)
        {
            if (_showLantern) return;
            switch (kind)
            {
                case ShowBang.Hop:
                case ShowBang.Cheer:
                    if (kind == ShowBang.Hop || _showBang % 2 == 1) pc.Avatar.PlayHop();
                    if (_showBang % 3 == 1) Voice(VoiceMood.Happy);
                    Sparkle(pos);
                    break;
                case ShowBang.Dance:   // nhún, xoay người, khua chân: mỗi tiếng nổ một kiểu
                    switch (_showBang % 3)
                    {
                        case 0: Sa(pc)?.PlayEmote(PetEmote.PawBat, 0.5f); break;
                        case 1: Sa(pc)?.PlayTrick(TrickKind.Spin); break;
                        default: pc.Avatar.PlayHop(); break;
                    }
                    if (_showBang % 3 == 1) Voice(VoiceMood.Happy);
                    Sparkle(pos);
                    break;
                case ShowBang.Flinch:
                    Idle(pc, IdleAct.EarTwitch, 0.8f);
                    if (loud >= 1f && Random.value < 0.35f) Voice(VoiceMood.Surprise);
                    break;
                case ShowBang.Shiver:
                    if (_run.Acting.Go == ShowSpot.Bush) _boundBushes?.Rustle(_showBush, 0.4f + loud * 0.4f, loud >= 1f ? 2 : 1);
                    else Idle(pc, IdleAct.EarTwitch, 0.8f);
                    if (Random.value < 0.25f) Voice(VoiceMood.Sad);
                    break;
            }
        }

        private void Sparkle(Vector3 pos) => _g.Burst(pos + Vector3.up * 0.7f, new Color(2.2f, 1.9f, 1.1f), 5, 1.2f, 0.04f, 0.35f, null, 0f, 2f);
    }
}
