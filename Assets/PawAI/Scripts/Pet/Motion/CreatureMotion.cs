using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Bộ chuyển động riêng từng loài cho thân da liền (Phase 20.4), C# thuần: nhận lệnh giống IPetAvatar (đi / chạy / ngủ / ăn / tắm / kêu / ngáp /
    /// tập / làm trò / tập tính / ra đòn / thủ / được vuốt ve / nhìn theo), tự đếm giờ từng việc, cộng các việc thành <see cref="MotionPose"/> rồi để
    /// bộ dựng của họ loài đổi ra xoay xương + IK chân trên <see cref="CreatureRig"/>.
    ///  * Mèo / Hổ (<see cref="FelineMotion"/>): đi chéo 4 nhịp → chạy nảy cong lưng, rình bò sát đất, lắc mông rồi vồ, cào, gầm, ngồi liếm chân,
    ///    vươn vai cúi chào, nằm cuộn đuôi; hổ nặng hơn, đầu thấp, đuôi buông.
    ///  * Chim (<see cref="BirdMotion"/>): nhảy cóc 2 chân, đầu giật từng nhịp, vỗ cánh bay lượn, rỉa lông, hót, mổ, xòe cánh chắn.
    ///  * Rắn (<see cref="SnakeMotion"/>): trườn sóng dọc thân, đầu giữ thẳng hướng, ngẩng cao như hổ mang, cuộn tròn, rụt cổ chữ S rồi phóng mổ, phun.
    ///  * Rồng (<see cref="DragonMotion"/>): đi nặng nề 4 chân, cánh màng gập / xòe / vỗ chậm mạnh, bay lượn, hít vào rồi phun, chồm gầm, quất đuôi.
    /// Đầu ra: xoay / dời cục bộ của từng xương (Rig.Local / Rig.Offset), vị trí / xoay / co giãn của cả thân, độ mở mắt, độ sáng mắt.
    /// Tất định theo seed (cùng lệnh, cùng dt → cùng dáng) để test được.
    /// </summary>
    public abstract class CreatureMotion
    {
        /// <summary>Dựng bộ chuyển động cho loài có thân da liền (null = loài chưa có).</summary>
        public static CreatureMotion Create(SculptSpec spec, SpeciesDef def, int seed)
        {
            if (spec == null || def == null) return null;
            switch (def.Id)
            {
                case Species.Cat:
                case Species.Tiger:
                    return new FelineMotion(spec, def, seed);
                case Species.Sparrow:
                    return new BirdMotion(spec, def, seed);
                case Species.Snake:
                    return new SnakeMotion(spec, def, seed);
                case Species.Dragon:
                    return new DragonMotion(spec, def, seed);
                default:
                    return null;
            }
        }

        public readonly CreatureRig Rig;
        public readonly SpeciesDef Def;
        protected readonly Random Rnd;

        // ================================================================ đầu vào (avatar gán mỗi frame)

        /// <summary>Tốc độ đi (m/giây của thế giới).</summary>
        public float Speed;

        public bool Sleep;

        /// <summary>
        /// Model 3D cứng (Hunyuan, da tự tính trọng số; bản chạy thử 12/12): không lăn ngửa / lăn tròn cả thân (trông như xoay cả model),
        /// chỉ nằm nghiêng nhẹ; chân không co lên trời khi nằm.
        /// </summary>
        public bool RigidMesh;

        /// <summary>Model cứng: thân nghiêng tối đa bấy nhiêu độ khi lăn / nằm.</summary>
        public const float RigidRollMax = 12f;

        /// <summary>
        /// Hướng mặt của model lúc nghỉ (Dat 17/12: model Teen+ gen sẵn đầu ngoái trái, xem <see cref="HeadAim"/>). Identity = nhìn thẳng.
        /// Đầu xoay bù ngược lại (chia cho cổ + đầu) nên dáng nghỉ nhìn thẳng, ngoái 2 bên đều nhau.
        /// </summary>
        public Quaternion FaceRest = Quaternion.Identity;

        /// <summary>
        /// Phần góc xoay đuôi để ở khớp gốc đuôi (1 = như cũ). Model 3D (Dat 17/12: "đuôi và mông không liền mạch"): khớp gốc ăn cả da mông,
        /// gập mạnh ở đó thì mông méo vuông, có nếp gấp. Để ít ở gốc, dồn phần còn lại sang đốt kế tiếp: đuôi vẫn hạ / vẫy đủ, mông giữ tròn.
        /// </summary>
        public float TailRootShare = 1f;

        /// <summary>Đang được vuốt ve bao nhiêu (0..1, đổi mượt).</summary>
        public float PettedGoal;

        /// <summary>Ngồi yên 0..1 (ngồi trên ghế gỗ): giữ dáng ngồi bao lâu cũng được, đổi mượt; đi thì tự đứng dậy.</summary>
        public float SitGoal;

        /// <summary>Cong thân chữ C (độ, + = vòng về bên trái): đầu ngoái ra sau, đuôi vòng về phía đầu (đuổi đuôi).</summary>
        public float BendGoal;

        /// <summary>Nằm ngửa phơi bụng 0..1 (đổi mượt: lăn nghiêng rồi ngửa hẳn).</summary>
        public float BellyGoal;

        /// <summary>Nhồi đệm 0..1 (2 chân trước giẫm giẫm lên đệm trước khi nằm, mắt lim dim).</summary>
        public float KneadGoal;

        protected float SitK, BendK, KneadK;

        // ---- 24/12: thân có trọng lượng (chỗ đứng thật, thịt mềm, đuôi trễ, vật cứng)

        /// <summary>Chỗ đứng + hướng + đà của thân trong thế giới; avatar báo bằng <see cref="Place"/>.</summary>
        public readonly BodyTrack Track = new BodyTrack();

        /// <summary>Số đo da thật của model 3D (null = thân da liền: dùng số đo theo xương).</summary>
        public BodyFit Fit
        {
            get => _fit;
            set
            {
                _fit = value;
                OnFit();
            }
        }

        private BodyFit _fit;

        /// <summary>Độ mềm của thịt 0..1 (mập thì cao, săn chắc thì thấp).</summary>
        public float Flab = 0.3f;

        /// <summary>Gió tại chỗ bé (m/s², thế giới) thổi vào đuôi, tai.</summary>
        public Vector3 Wind;

        /// <summary>Vật cứng quanh bé (toạ độ thế giới), avatar cập nhật; null / rỗng = không có gì để tránh.</summary>
        public System.Collections.Generic.List<Solid> Solids;

        /// <summary>Tính cách theo cách nuôi (0..1): dễ thương hay nằm phơi bụng, cuộn tròn; ngầu hay nằm nhân sư canh gác.</summary>
        public float Cute = 0.3f, Cool = 0.2f;

        /// <summary>
        /// Độ dẻo của dáng đi 0..1 (26/12, Dat: "child và teen hiện tại còn hơi cứng"): sống lưng lượn, vai và hông nhô so le, đầu gật theo bước, đứng yên thì
        /// dồn trọng tâm qua lại. 0 = Baby (giữ nguyên dáng cũ, Dat đã ưng).
        /// </summary>
        public float Supple;

        /// <summary>Độ dẻo theo tuổi.</summary>
        public static float SuppleOf(EvolutionStage stage) => stage == EvolutionStage.Baby ? 0f : 1f;

        /// <summary>Báo chỗ đứng của avatar trong thế giới (gọi mỗi frame trước Update). Không gọi thì coi như chạy thẳng.</summary>
        public void Place(Vector3 world, float yaw) => Track.Place(world, yaw);

        /// <summary>Vừa có số đo da: tính lại độ hạ người khi nằm / ngồi.</summary>
        protected virtual void OnFit() { }

        /// <summary>Thân 4 chân có trọng lượng: xoay có đà, nhảy có lấy đà — đáp, chân bám đất thế giới.</summary>
        protected virtual bool HasWeight => false;

        /// <summary>Tốc độ xoay tối đa (độ/giây): chạy, đánh nhau thì phải nhanh.</summary>
        protected virtual float TurnSpeed => 420f;

        /// <summary>Điểm cần nhìn (toạ độ local của avatar), null = nhìn thẳng.</summary>
        public Vector3? LookAt;

        /// <summary>Đang nhìn chủ (điểm nhìn là camera người chơi): nhìn một lúc thì chớp chậm "yêu" (<see cref="BlinkRhythm"/>).</summary>
        public bool OwnerGaze;

        /// <summary>Nhịp chớp mắt (chớp nhanh / đôi / chậm / chớp "yêu" khi nhìn chủ) — bảng DEV / test đọc được.</summary>
        public readonly BlinkRhythm Blinks;

        /// <summary>Biểu cảm: mở mắt 0..1, ủ rũ 0..1 (tai cụp, đuôi buông), ốm 0..1 (run rẩy).</summary>
        public float LookEyeOpen = 1f, Droop, Sick;

        /// <summary>Cỡ đang hiện (model nhân bấy nhiêu) — đổi m/giây thế giới ra m/giây của model, nhảy cao theo cỡ.</summary>
        public float Scale = 1f;

        /// <summary>Vườn (Phase 20.5): bé muốn bay lên (chim lượn quanh cây, rồng bay một vòng).</summary>
        public bool FlyWish;

        /// <summary>Vườn: bay ở độ cao này (m local của avatar) khi FlyWish — &lt;= 0 = độ cao lượn thường của loài.</summary>
        public float FlyHeight = -1f;

        /// <summary>Vườn: đi rình 0..1 (hạ thấp người, đầu vươn, đuôi buông, bước chậm) — hổ rình mồi, mèo rình bướm.</summary>
        public float Prowl;

        /// <summary>Vườn (Phase 21.5): đang tắm hồ — không bay, không tự làm tập tính (tắm xong mới chải lông / rỉa lông).</summary>
        public bool Bathing;

        /// <summary>Vườn (Phase 21.5): đang bơi 0..1 — nổi trên mặt nước: ngẩng đầu, ngực ngửa nhẹ, 4 chân quạt nước, đuôi duỗi làm bánh lái.</summary>
        public float Swim;

        /// <summary>Phase 24: dáng theo cảm xúc (ủ rũ, tung tăng, lảo đảo, nghiêng vào khúc cua) — avatar gán mỗi frame.</summary>
        public BodyMood Mood;

        /// <summary>G109: bé này lúc rảnh hay làm dáng nào (0..1 → dáng, null = tự rút trong bộ dáng của loài), nhân khoảng nghỉ giữa 2 dáng.</summary>
        public Func<double, IdleAct?> IdleTaste;
        public float IdleRest = 1f;

        // ================================================================ đầu ra

        /// <summary>Vị trí / xoay / co giãn của cả thân (toạ độ local của avatar; vị trí đã nhân cỡ).</summary>
        public Vector3 RootPos;
        public Quaternion RootRot = Quaternion.Identity;
        public Vector3 RootScale = Vector3.One;

        /// <summary>Mắt mở 0..1 (chớp, ngủ, lim dim khi được vuốt ve) và mắt lóe sáng 0..1.</summary>
        public float EyeOpen = 1f, EyeGlow;

        /// <summary>Đang bay 0..1.</summary>
        public float Air => HoverHeight > 0f ? Clamp01(Hover / HoverHeight) : 0f;

        /// <summary>Tư thế frame vừa rồi (bảng DEV / test đọc được).</summary>
        public MotionPose Last;

        /// <summary>Thân chạm / rời đất trong khung hình vừa rồi (bước, bật nhảy, đáp, nằm xuống, đứng dậy).</summary>
        public readonly List<BodyTouch> Touches = new List<BodyTouch>(6);

        protected void Touch(BodyTouchKind kind, float force, int paw = -1) => Touches.Add(new BodyTouch(kind, force, paw));

        // ================================================================ trạng thái

        protected float Clock, Phase, MoveBlend, SleepBlend, Petted, Hover, IdleClock, SwimBlend;
        protected float HopT = -1f, EatT = -1f, BatheT = -1f, RefuseT = -1f, CryT = -1f, YawnT = -1f, TrainT = -1f, TrainSeconds = 4f;
        protected float TrickT = -1f, ActT = -1f, ActSeconds = 2.5f, NextAct = 6f;
        protected float AtkT = -1f, AtkWindup = 0.3f, AtkHold;
        protected float GuardK, GuardGoal;
        protected IdleAct Act;
        protected TrickKind Trick;
        protected AttackMotion AtkMotion;
        protected float LookYaw, LookPitch;
        protected float EarFlickTimer = 4f, EarFlickT = -1f;
        protected int EarFlickSide;
        private Vector3 _perch, _perchGoal;

        // ---- Phase 24: cử chỉ nói nhu cầu (gãi, thở dài, gà gật, nằm phịch...) ----
        protected float EmoteT = -1f;
        private float EmoteSeconds;
        protected PetEmote Emote;
        private float _emoteShut;

        protected CreatureMotion(SculptSpec spec, SpeciesDef def, int seed)
        {
            Rig = new CreatureRig(spec);
            Def = def;
            Rnd = new Random(seed);
            Blinks = new BlinkRhythm(new Random(seed * 31 + 7));   // Random riêng: chớp mắt không xáo trộn nhịp tập tính
            Spec = spec;
        }

        protected readonly SculptSpec Spec;

        // ================================================================ thông số theo loài

        /// <summary>Tốc độ (m/giây thế giới) để đi hết cỡ.</summary>
        protected virtual float MoveRef => 1.3f;

        /// <summary>Bay được (chim, rồng) + độ cao lượn (m local của avatar).</summary>
        protected virtual float HoverHeight => 0f;

        /// <summary>Tốc độ thế giới từ đó chuyển sang bay (đi bộ trong vườn 1,6 m/giây, chạy 3,4).</summary>
        protected virtual float FlyFrom => 2.4f;

        /// <summary>Tâm thân cao bấy nhiêu (m, cỡ gốc): xoay / lăn cả thân quanh đây cho khỏi chìm xuống đất.</summary>
        protected virtual float BodyCenter => 0.25f;

        /// <summary>Tâm xoay cả thân theo tư thế hiện tại (đang nằm thì tâm thấp xuống: lăn ra đất không bị lơ lửng).</summary>
        protected virtual float PivotHeight(ref MotionPose p) => BodyCenter;

        // ================================================================ lệnh

        /// <summary>Nhảy lên mừng: mỗi lần 1 kiểu (bật thẳng, xoáy người, nhún 2 nhịp).</summary>
        public void PlayHop()
        {
            if (Later(PlayHop)) return;
            if (!HasWeight)
            {
                HopT = 0f;
                return;
            }
            if (SleepBlend > 0.3f)   // vừa bị gọi dậy: vươn vai thay cho bật nhảy từ dáng nằm
            {
                PlayIdle(IdleAct.Stretch, 1.9f);
                return;
            }
            if (Leaping) return;   // đang lấy đà / trên không: nhảy cho xong đã
            _hops = (_hops + 1 + Rnd.Next(2)) % 3;
            StartJump((JumpKind)_hops);
        }

        /// <summary>Nhảy tại chỗ đúng 1 kiểu (bảng DEV, công cụ xem trước).</summary>
        public void PlayHop(JumpKind kind)
        {
            if (!HasWeight) PlayHop();
            else StartJump(kind);
        }

        /// <summary>Bật nhảy trong trận: cảnh tự nâng thân lên, ở đây chỉ làm dáng (lấy đà, vươn, co chân, duỗi chân đáp) khớp `seconds` giây.</summary>
        public void PlayLeap(float seconds)
        {
            _lounge.End(4f);
            if (!HasWeight)
            {
                HopT = 0f;
                return;
            }
            StartJump(JumpKind.Over);
            float t = Math.Max(0.2f, seconds);
            _jump.Ant = 0.05f;
            _jump.Air = t - 0.05f;
        }

        public void PlayEat()
        {
            if (!Later(PlayEat)) EatT = 0f;
        }

        public void PlayBathe()
        {
            if (!Later(PlayBathe)) BatheT = 0f;
        }

        public void PlayRefuse()
        {
            if (!Later(PlayRefuse)) RefuseT = 0f;
        }

        public void PlayCry()
        {
            if (!Later(PlayCry)) CryT = 0f;
        }

        public void PlayYawn()
        {
            if (!Later(PlayYawn)) YawnT = 0f;
        }

        // ---- 1 lúc 1 việc: đang nằm dưới đất thì đứng dậy xong mới làm việc khác (26/12) ----

        private readonly LoungeMove _lounge = new LoungeMove();
        private Action _after;
        private float _afterLeft;

        /// <summary>Nằm chơi (lăn ngửa, nằm vật ra): test / bảng DEV / cảnh đọc.</summary>
        public LoungeMove Lounge => _lounge;

        /// <summary>Đang nằm, đang lăn hoặc đang bò dậy: cảnh khoan dời, khoan xoay bé.</summary>
        public bool OnFloor => _lounge.Down > 0.12f || (!Sleep && SleepBlend > 0.35f);

        /// <summary>Có việc đang chờ bé đứng dậy.</summary>
        public bool Waiting => _after != null;

        /// <summary>Cảnh cần bé đi: thôi nằm chơi, dậy nhanh hơn thường.</summary>
        public void GetUp() => _lounge.End(1.7f);

        /// <summary>true = bé đang nằm: việc này được hẹn lại, đứng dậy xong tự làm (hẹn sau đè hẹn trước, quá lâu thì bỏ).</summary>
        private bool Later(Action act)
        {
            _lounge.End(1.5f);
            if (!OnFloor)
            {
                _after = null;
                return false;
            }
            _after = act;
            _afterLeft = 3f;
            return true;
        }

        private void StepLounge(float dt)
        {
            if (Speed > 0.15f || Bathing || SwimBlend > 0.1f) _lounge.End(1.7f);
            else if (Sleep || GuardGoal > 0f) _lounge.End();
            float was = _lounge.Down;
            _lounge.Step(dt, BellyGoal > 0.5f && !Sleep && Speed < 0.15f, Acting || Leaping || SleepBlend > 0.1f);
            if (HasWeight && was < 0.6f && _lounge.Down >= 0.6f) Touch(BodyTouchKind.Lie, 0.5f);
            else if (HasWeight && was > 0.85f && _lounge.Down <= 0.85f) Touch(BodyTouchKind.Rise, 0.4f);
            if (_after == null) return;
            if (_lounge.Down < 0.01f && (Sleep || SleepBlend < 0.01f))
            {
                Action act = _after;
                _after = null;
                act();
            }
            else if ((_afterLeft -= dt) <= 0f) _after = null;
        }

        public void PlayTrain(float seconds)
        {
            if (Later(() => PlayTrain(seconds))) return;
            TrainSeconds = Math.Max(0.5f, seconds);
            TrainT = 0f;
        }

        public void PlayTrick(TrickKind kind)
        {
            if (Later(() => PlayTrick(kind))) return;
            Trick = kind;
            TrickT = 0f;
        }

        /// <summary>Tập tính của loài (đang làm việc khác thì tự thôi).</summary>
        public void PlayIdle(IdleAct act, float seconds = 2.6f)
        {
            if (act == IdleAct.RollOver)   // lăn ngửa có bộ riêng: nằm → lăn → lăn về → dậy, không bị cắt ngang
            {
                ActT = -1f;
                _after = null;
                _lounge.Start(false, seconds);
                return;
            }
            if (Later(() => PlayIdle(act, seconds))) return;
            Act = act;
            ActSeconds = Math.Max(0.8f, seconds);
            ActT = 0f;
        }

        /// <summary>Ra đòn theo kiểu đòn: lấy đà `windup` giây (chạm đối thủ đúng lúc hết), giữ dáng `hold` giây, rồi thu về.</summary>
        public void PlayAttack(AttackMotion motion, float windup, float hold = 0f)
        {
            _lounge.End(4f);   // có đòn thì bật dậy ngay, không bắt trận đấu chờ
            _after = null;
            AtkMotion = motion;
            AtkWindup = Math.Max(0.06f, windup);
            AtkHold = Math.Max(0f, hold);
            AtkT = 0f;
            Claws++;
        }

        public void CancelAttack()
        {
            if (AtkT >= 0f && AtkT < AtkWindup) AtkT = AtkWindup + AtkHold;
        }

        public void SetGuard(float amount) => GuardGoal = Clamp01(amount);

        /// <summary>Phase 24: diễn 1 cử chỉ nói nhu cầu / cảm xúc (dài <see cref="PetEmotes.Seconds"/>).</summary>
        public void PlayEmote(PetEmote emote) => PlayEmote(emote, 0f);

        /// <summary>
        /// Diễn 1 lượt cử chỉ kéo dài đúng `seconds` giây (≤ 0 = độ dài chuẩn). 17/12 (Dat: "giảm tốc độ ăn lại, hình ảnh thôi"):
        /// bữa ăn kéo 1 lượt nhai cho khớp cả miếng, không lặp lượt ngắn liên hồi.
        /// </summary>
        public void PlayEmote(PetEmote emote, float seconds)
        {
            if (emote == PetEmote.None) return;
            if (emote == PetEmote.Flop)
            {
                ActT = -1f;
                _after = null;
                _lounge.Start(true, seconds > 0.1f ? seconds : PetEmotes.Seconds(emote));
                return;
            }
            if (SwipeMotion.Is(emote)) _lounge.End(4f);
            else if (Later(() => PlayEmote(emote, seconds))) return;
            EmoteSeconds = seconds > 0.1f ? seconds : 0f;
            if (emote == PetEmote.PawBat) PawLeft = !PawLeft;   // vờn bóng: đổi chân mỗi lần khều
            else if (SwipeMotion.Is(emote))   // cào: chân do trận săn chọn (đổi mỗi nhát)
            {
                PawLeft = SwipeMotion.Left(emote);
                Claws++;
            }
            Emote = emote;
            EmoteT = 0f;
        }

        /// <summary>Cảnh đang tự xoay bé theo 1 đường cong êm (đuổi đuôi): thân bám sát hướng đó thay vì xoay trễ có đà.</summary>
        public bool TurnLed;

        /// <summary>Số nhát đã ra: mỗi nhát cào kế tiếp đổi 1 kiểu (móc ngang, bổ dọc, móc ngược).</summary>
        protected int Claws { get; private set; }

        /// <summary>Phần góc đầu mà model 3D phải tự chia sang cổ (0 = bộ chuyển động đã chia sẵn trong Rig).</summary>
        public virtual float NeckShareLeft => ModelPose.NeckShare;

        /// <summary>Lần vờn bóng này dùng chân trước trái (false = phải).</summary>
        protected bool PawLeft { get; private set; }

        /// <summary>Cử chỉ đang diễn (None = không).</summary>
        public PetEmote CurrentEmote => EmoteT >= 0f ? Emote : _lounge.OnSide && (_lounge.Wanted || _lounge.Down > 0f) ? PetEmote.Flop : PetEmote.None;

        /// <summary>Nằm cuộn / nằm nghiêng quay mặt về bên nào của bé: +1 phải, −1 trái, 0 = tự chọn (nằm ghế: quay ra trước, không úp mặt vào lưng tựa).</summary>
        public float Lean;

        /// <summary>Đậu lên vật (local của avatar): đổi chỗ đậu thì nhảy 1 cái theo vòng cung qua khỏi mép vật.</summary>
        public void SetPerch(Vector3 localOffset)
        {
            bool move = (localOffset - _perchGoal).LengthSquared() > 0.01f;
            float up = localOffset.Y - _perch.Y;
            _perchGoal = localOffset;
            if (!move) return;
            _lounge.End(4f);
            if (HasWeight) StartJump(up < -0.08f ? JumpKind.Down : JumpKind.Up);
            else HopT = 0f;
        }

        /// <summary>
        /// Khổ người của bé này lúc ngồi, ở cỡ gốc (Scale = 1): dựng 1 bản y hệt, cho ngồi xuống rồi đo da. Tốn vài chục nghìn phép tính: gọi 1 lần rồi giữ.
        /// </summary>
        public SitBox MeasureSit()
        {
            CreatureMotion m = Create(Spec, Def, 3);
            if (m == null || Fit == null) return SitBox.Default;
            m.RigidMesh = RigidMesh;
            m.FaceRest = FaceRest;
            m.TailRootShare = TailRootShare;
            m.HardBack = HardBack;
            m.Supple = Supple;
            m.Cute = Cute;
            m.Cool = Cool;
            m.Fit = Fit;
            m.Flab = Flab;
            m.SitGoal = 1f;
            for (int i = 0; i < 90; i++) m.Update(1f / 30f);
            return m.SitExtent();
        }

        protected virtual SitBox SitExtent() => SitBox.Default;

        // ================================================================ nhảy (24/12)

        /// <summary>Kiểu nhảy: bật thẳng 4 chân, xoáy người trên không, nhún 2 nhịp, phóng lên chỗ cao, nhảy xuống, vọt qua (trong trận).</summary>
        public enum JumpKind { Pronk = 0, Twist = 1, Bounce = 2, Up = 3, Down = 4, Over = 5 }

        protected struct JumpMove
        {
            public bool On;
            public JumpKind Kind;
            public float T, Ant, Air, Land, Height, Side;
            public Vector3 From;
            public float Fall;     // tốc độ rơi lúc chạm đất (m/s)
            public Vector2 Glide;  // tốc độ lao ngang lúc chạm đất (m/s, toạ độ avatar)

            /// <summary>0..1 lấy đà; 0..1 trên không; 0..1 đáp (mỗi pha chạy riêng).</summary>
            public float A => Clamp01(T / Ant);
            public float S => Clamp01((T - Ant) / Air);
            public float L => Clamp01((T - Ant - Air) / Land);
            /// <summary>Như S nhưng chạy tiếp quá 1 sau khi chạm đất.</summary>
            public float U => Math.Max(0f, (T - Ant) / Air);
            public bool Flying => On && T > Ant && T < Ant + Air;
        }

        protected JumpMove Jump => _jump;
        private JumpMove _jump;
        private int _hops;

        /// <summary>Đang lấy đà / trên không.</summary>
        public bool Leaping => _jump.On && _jump.T < _jump.Ant + _jump.Air;

        /// <summary>Kiểu nhảy đang diễn (null = không nhảy) — bảng DEV / test đọc.</summary>
        public JumpKind? CurrentJump => _jump.On ? _jump.Kind : (JumpKind?)null;

        private void StartJump(JumpKind kind)
        {
            Vector3 d = _perchGoal - _perch;
            float flat = new Vector2(d.X, d.Z).Length();
            _jump = new JumpMove { On = true, Kind = kind, From = _perch, Side = Rnd.Next(2) == 0 ? -1f : 1f, Ant = 0.13f, Air = 0.42f, Land = 0.24f, Height = 0.28f };
            switch (kind)
            {
                case JumpKind.Twist: _jump.Height = 0.3f; _jump.Air = 0.46f; break;
                case JumpKind.Bounce: _jump.Height = 0.15f; _jump.Air = 0.56f; break;
                case JumpKind.Up:   // vọt cao hơn mép vật rồi mới đáp xuống mặt
                    _jump.Ant = 0.22f;
                    _jump.Air = Clamp(0.34f + 0.12f * flat + 0.1f * Math.Abs(d.Y), 0.34f, 0.7f);
                    _jump.Height = 0.2f + 0.42f * Math.Max(0f, d.Y);
                    _jump.Land = 0.28f;
                    break;
                case JumpKind.Down:
                    _jump.Ant = 0.2f;
                    _jump.Air = Clamp(0.3f + 0.12f * flat + 0.08f * Math.Abs(d.Y), 0.3f, 0.65f);
                    _jump.Height = 0.13f + 0.05f * flat;
                    _jump.Land = 0.32f;
                    break;
                case JumpKind.Over: _jump.Height = 0f; _jump.Land = 0.22f; break;
            }
            _jump.Fall = kind == JumpKind.Over ? 1.6f : Math.Max(0f, (kind == JumpKind.Bounce ? 0.8f * Tau : 4f) * _jump.Height - d.Y) / _jump.Air;
            _jump.Glide = new Vector2(d.X, d.Z) * (flat > 1.5f * _jump.Air ? 1.5f / flat : 1f / _jump.Air);
        }

        /// <summary>Chạy 1 khung của cú nhảy; trả độ cao nhấc thêm (m thế giới).</summary>
        private float StepJump(float dt, ref MotionPose p)
        {
            if (!_jump.On)
            {
                _perch = Vector3.Lerp(_perch, _perchGoal, 1f - MathF.Exp(-dt * 6f));   // chỗ đậu nhích nhẹ (ghế, đu quay): đi theo
                return 0f;
            }
            float was = _jump.T, land = _jump.Ant + _jump.Air, mid = _jump.Ant + 0.5f * _jump.Air;
            _jump.T += dt;
            if (was < _jump.Ant && _jump.T >= _jump.Ant) Touch(BodyTouchKind.Jump, Clamp01(0.35f + 1.2f * _jump.Height));
            if (_jump.Kind == JumpKind.Bounce && was < mid && _jump.T >= mid) Touch(BodyTouchKind.Land, 0.3f);
            if (was < land && _jump.T >= land) Touch(BodyTouchKind.Land, Clamp01(_jump.Fall / 4f));
            float s = _jump.S, lift;
            if (_jump.Kind == JumpKind.Bounce)   // giữa 2 nhịp chân chạm đất: thân lượn qua đáy, không gãy góc
            {
                float e = 0.34f * (1f - Smooth(0.62f, 0.85f, s)), x = MathF.Sin(s * Tau);
                lift = _jump.Height * (MathF.Sqrt(x * x + e * e) - e) / (MathF.Sqrt(1f + e * e) - e) * Lerp(1f, 0.8f, Smooth(0.35f, 0.65f, s));
            }
            else lift = _jump.Height * 4f * s * (1f - s);
            _perch = Vector3.Lerp(_jump.From, _perchGoal, s);
            JumpPose(_jump, ref p);
            if (_jump.L >= 1f) _jump.On = false;
            return lift;
        }

        /// <summary>Dáng nhảy theo pha (thú 4 chân ghi đè).</summary>
        protected virtual void JumpPose(JumpMove j, ref MotionPose p) { }

        /// <summary>Đang bận việc gì (không tự làm tập tính).</summary>
        /// <summary>Đang làm 1 dáng lúc rảnh.</summary>
        public bool IdleNow => ActT >= 0f;

        public bool Busy => Acting || _lounge.Wanted || _lounge.Down > 0f;

        /// <summary>Như <see cref="Busy"/> nhưng không kể nằm lăn: có việc này thì khoan nằm xuống.</summary>
        private bool Acting => EatT >= 0f || TrickT >= 0f || TrainT >= 0f || BatheT >= 0f || CryT >= 0f || YawnT >= 0f || AtkT >= 0f || GuardK > 0.01f || EmoteT >= 0f;

        public bool Attacking => AtkT >= 0f;

        // ================================================================ mỗi frame

        public void Update(float dt)
        {
            if (!(dt > 0f)) dt = 1e-4f;
            if (dt > 0.1f) dt = 0.1f;
            CleanInput();
            Clock += dt;
            Track.Update(dt, Speed, HasWeight ? TurnSpeed : 1e5f, TurnLed);
            // nằm xuống từ từ (hạ mông, rồi hạ ngực), đứng dậy nhanh hơn; đang nhảy vào ổ thì đáp xong mới nằm
            float lieRate = !HasWeight ? 1.4f : Sleep ? (Leaping ? 0f : 0.8f) : Speed > 0.3f ? 2.6f : 1.3f;
            float slept = SleepBlend;
            SleepBlend = Toward(SleepBlend, Sleep ? 1f : 0f, dt * lieRate);
            Touches.Clear();
            if (HasWeight && slept < 0.55f && SleepBlend >= 0.55f) Touch(BodyTouchKind.Lie, 0.6f);        // ngực, hông chạm nệm
            else if (HasWeight && slept > 0.9f && SleepBlend <= 0.9f) Touch(BodyTouchKind.Rise, 0.4f);    // chống chân dậy
            MoveBlend = Toward(MoveBlend, Clamp01(Speed / MoveRef), dt * 4f);
            Petted = Toward(Petted, Clamp01(PettedGoal), dt * 3f);
            SwimBlend = Toward(SwimBlend, Bathing ? Clamp01(Swim) : 0f, dt * 2.5f);
            GuardK = Toward(GuardK, GuardGoal, dt * (GuardGoal > GuardK ? 9f : 4f));
            SitK = Toward(SitK, Clamp01(SitGoal), dt * 2.2f);
            BendK = Damp(BendK, Clamp(BendGoal, -80f, 80f), 5f, dt);
            StepLounge(dt);
            KneadK = Toward(KneadK, Clamp01(KneadGoal), dt * 3f);
            float m = MoveBlend * (1f - SleepBlend);

            // bay: lượn lên khi muốn bay / chạy nhanh, đứng yên lâu thì đáp xuống, ngủ thì đáp hẳn
            if (m > 0.05f) IdleClock = 0f;
            else IdleClock += dt;
            bool fly = HoverHeight > 0f && !Sleep && !Bathing && (FlyWish || (Speed >= FlyFrom && m > 0.05f) || (Hover > 0.02f && IdleClock < 2.5f) || WantsAir());
            float height = FlyWish && FlyHeight > 0f ? FlyHeight : HoverHeight;
            Hover = Toward(Hover, fly ? height : 0f, dt * (fly ? 1.1f : 0.8f) * Math.Max(1f, Math.Max(height, Hover) / Math.Max(0.05f, HoverHeight) * 0.6f));   // bay cao thì lên / xuống nhanh hơn

            var p = new MotionPose();
            _emoteShut = 0f;
            Locomotion(dt, m, ref p);
            MoodPose(m, ref p);
            Actions(dt, m, ref p);
            HeldPose(m, ref p);
            if (SwimBlend > 0f) SwimPose(SwimBlend, m, ref p);
            if (SleepBlend > 0f) SleepPose(SleepBlend, ref p);
            LookPose(dt, ref p);
            if (Petted > 0f) PettedPose(Petted, ref p);
            Blink(dt);
            EyeGlow = Clamp01(p.Glare);

            // cả thân: nhảy, lượn, đậu, xoay, lăn, run khi ốm
            float hop = StepJump(dt, ref p);
            Vector3 squash = Vector3.One;
            if (HopT >= 0f)
            {
                HopT += dt / 0.45f;
                float t = Clamp01(HopT);
                hop = 4f * 0.28f * t * (1f - t);
                float s = Bell(t);
                squash = new Vector3(1f - 0.05f * s, 1f + 0.08f * s, 1f - 0.05f * s);
                p.Tuck = Math.Max(p.Tuck, s * 0.8f);
                if (HopT >= 1f) HopT = -1f;
            }
            float shiver = Sick >= 0.5f ? MathF.Sin(Clock * 55f) * 2.2f * Sick : 0f;
            if (RigidMesh)
            {
                p.RollSide = Clamp(p.RollSide, -RigidRollMax, RigidRollMax);
                if (p.Lie > 0.05f) p.Tuck *= 1f - Clamp01(p.Lie);
            }
            if (MathF.Abs(p.Side) > 0.01f)   // nằm nghiêng: hông đổ hẳn sang 1 bên, ngực đổ ít hơn (cột sống xoắn trong Solve), chân duỗi
                p.RollSide = Lerp(p.RollSide, -SideRoll * MathF.Sign(p.Side), Smooth(0.15f, 1f, MathF.Abs(p.Side)));
            if (MathF.Abs(p.Curl) > 0.01f) p.RollSide += 14f * Clamp(p.Curl, -1f, 1f);
            float belly = Clamp01(p.Belly);
            if (belly > 0f)   // nằm ngửa (kênh riêng, model cứng vẫn lăn): nghiêng dần qua 1 bên rồi ngửa hẳn, ưỡn qua ưỡn lại
            {
                float wriggle = (MathF.Sin(Clock * 1.5f) * 6f + MathF.Sin(Clock * 0.67f) * 5f) * (1f - 0.8f * SleepBlend);
                p.RollSide = Lerp(p.RollSide, BellyRoll + wriggle * Smooth(0.6f, 1f, belly), Smooth(0f, 1f, belly));
                p.Tuck = Math.Max(p.Tuck, BellyTuck * Smooth(0.5f, 1f, belly) * (1f - Clamp01(p.Limp)));
            }
            float lag = HasWeight ? Track.Lag : 0f;   // hướng thân hiện còn trễ so với hướng avatar
            Quaternion rot = Euler(0f, p.Spin - lag, shiver + p.RollSide);
            Vector3 pivot = new Vector3(0f, PivotHeight(ref p) * Scale, 0f);
            Loft = Math.Max(0f, hop + p.Leap * Scale) + Hover;
            RootPos = new Vector3(0f, hop + Hover + p.Leap * Scale, 0f) + _perch + _push + (pivot - Rotate(rot, pivot));
            RootRot = rot;
            float breathe = MathF.Sin(Clock * (Sleep ? 1.8f : 2.6f)) * (Sleep ? 0.016f : 0.007f);
            RootScale = squash * new Vector3(1f, 1f + p.Squash + breathe, 1f);

            Rig.Reset();
            Solve(dt, m, ref p);
            Rig.Fk();
            if (HasWeight)
            {
                _ease ??= new PoseEase(Rig.Names);
                if (Track.Jumped) _ease.Reset();
                if (_ease.Step(Rig, dt, !Attacking && !Jump.Flying && MoveBlend < 0.05f && (p.Lie > 0.01f || p.Sit > 0.01f || p.Belly > 0.01f || MathF.Abs(p.RollSide) > 2f))) Rig.Fk();
                Rise(dt, ref p);
                Avoid(dt);
                Flesh(dt, ref p);
            }
            Last = p;
            Broken = !Sound();
        }

        /// <summary>Khung vừa rồi ra số hỏng (NaN / vô cực): avatar không được đưa vào xương, phải dựng lại bộ chuyển động.</summary>
        public bool Broken { get; private set; }

        /// <summary>Số cảnh đưa vào mà hỏng (điểm nhìn, gió... đo lúc vật cha bị thu về cỡ 0) thì bỏ, đừng để ngấm vào lò xo đuôi / thịt / chân.</summary>
        private void CleanInput()
        {
            if (!float.IsFinite(Speed)) Speed = 0f;
            if (!float.IsFinite(Scale)) Scale = 1f;
            if (!float.IsFinite(PettedGoal)) PettedGoal = 0f;
            if (!float.IsFinite(Flab)) Flab = 0.3f;
            if (LookAt.HasValue && !Finite(LookAt.Value)) LookAt = null;
            if (!Finite(Wind)) Wind = Vector3.Zero;
        }

        private bool Sound()
        {
            if (!Finite(RootPos) || !Finite(RootRot) || !Finite(RootScale)) return false;
            for (int i = 0; i < Rig.Count; i++)
                if (!Finite(Rig.Local[i]) || !Finite(Rig.Offset[i])) return false;
            return true;
        }

        /// <summary>Nằm nghiêng: hông đổ bấy nhiêu độ.</summary>
        protected const float SideRoll = 74f;

        /// <summary>Thân đang nhấc khỏi mặt đất bấy nhiêu (m thế giới): nhảy, vồ, bay.</summary>
        protected float Loft { get; private set; }

        /// <summary>Mặt đất / mặt ghế dưới chân bé (y trong toạ độ avatar) và gốc của bộ xương trên mặt đó (toạ độ avatar, mặt phẳng ngang).</summary>
        protected float FloorY => _perch.Y;
        protected Vector3 Stand => _perch + _push;

        /// <summary>
        /// Đang ngồi trên ván xích đu (màn chơi tự dời cả avatar): X = nửa bề ngang ván, Y = nửa chiều sâu, Z = tâm ván ở trước gốc avatar bao xa (m thế giới).
        /// Không tránh vật quanh đó; đuôi nằm trên ván, ra khỏi mép thì buông thõng. null = không ngồi ván.
        /// </summary>
        public Vector3? Plank;

        /// <summary>Đang đậu trên ghế / trong ổ hoặc đang nhảy lên đó.</summary>
        protected bool Perched => _perchGoal.LengthSquared() > 0.0025f || _perch.LengthSquared() > 0.0025f;

        // ---------------------------------------------------------------- toạ độ model ↔ thế giới

        /// <summary>Điểm của model (sau khi tính xương) → vị trí thế giới.</summary>
        public Vector3 ToWorld(Vector3 model) => Track.Pos + Rotate(Euler(0f, Track.Goal, 0f), RootPos + Rotate(RootRot, model * RootScale * Scale));

        /// <summary>Vectơ thế giới (m) → vectơ trong toạ độ model.</summary>
        protected Vector3 ToModelDir(Vector3 world) => Rotate(Inv(RootRot), Rotate(Inv(Euler(0f, Track.Goal, 0f)), world)) / Math.Max(1e-4f, Scale);

        // ---------------------------------------------------------------- không đi xuyên vật cứng

        private Vector3 _push;   // lùi hình bé ra khỏi vật cứng (toạ độ avatar, mặt phẳng ngang)

        /// <summary>Hình bé đang phải nhích ra bao xa để không đâm vào vật (m) — test / bảng DEV đọc.</summary>
        public float Pushed => _push.Length();

        /// <summary>Lúc này có tránh vật cứng không: đang ăn thì mặt phải vào tô, đang ngồi trên vật / tắm / nhảy thì thôi.</summary>
        protected bool AvoidsSolids => Solids != null && Solids.Count > 0 && !Perched && !Plank.HasValue && !Bathing && EatT < 0f && !(EmoteT >= 0f && PetEmotes.IsMeal(Emote));

        /// <summary>Đầu, ngực, hông là 3 quả cầu: đẩy ngang cả hình bé cho tới khi không quả nào nằm trong vật cứng (tối đa 0,45 m).</summary>
        private void Avoid(float dt)
        {
            Vector3 need = Vector3.Zero;
            if (AvoidsSolids && !Track.Jumped)
            {
                Quaternion face = Euler(0f, Track.Goal, 0f);
                Vector3 now = Rotate(face, _push);
                for (int pass = 0; pass < 4; pass++)
                {
                    bool hit = false;
                    for (int k = 0; BodyBall(k, out Vector3 c, out float r); k++)
                    {
                        if (r <= 0f) continue;
                        c = ToWorld(c) - now + need;
                        for (int i = 0; i < Solids.Count; i++)
                        {
                            if (Solids[i].Top < Track.Pos.Y + 0.1f) continue;   // bậc thấp, vỉa đá: bước lên được
                            if (!Solids[i].PushFlat(c, r * Scale, out Vector3 push)) continue;
                            need += push;
                            c += push;
                            hit = true;
                        }
                    }
                    if (!hit) break;
                }
                float l = need.Length();
                if (l > 0.45f) need *= 0.45f / l;
                need = Rotate(Inv(face), need);
            }
            _push = Damp(_push, need, need.LengthSquared() > _push.LengthSquared() ? 45f : 7f, dt);
            if (need == Vector3.Zero && _push.LengthSquared() < 1e-7f) _push = Vector3.Zero;
        }

        /// <summary>Quả cầu thứ k đo thân bé (toạ độ model): đầu, ngực, hông, rồi các điểm da nhô ra nhất (mõm, tai, mông...). false = hết; bán kính 0 = bỏ qua.</summary>
        protected virtual bool BodyBall(int k, out Vector3 center, out float radius)
        {
            center = Vector3.Zero;
            radius = 0f;
            return false;
        }

        // ---------------------------------------------------------------- thịt mềm

        /// <summary>Sau khi khớp đã trôi êm: chỗ nào của đầu còn chìm dưới đất thì nhấc cả thân lên bấy nhiêu.</summary>
        protected virtual void Rise(float dt, ref MotionPose p) { }

        private PoseEase _ease;

        /// <summary>Số lần khớp bị đỡ cho khỏi giật (test / bảng DEV đọc).</summary>
        public int PopsCaught => _ease?.Caught ?? 0;

        private FleshSprings _flesh;
        protected Func<Vector3, Vector3> World, Model;

        /// <summary>Độ lệch lớn nhất của thịt mềm (m) — test / bảng DEV đọc.</summary>
        public float FleshOffset => _flesh?.Largest ?? 0f;

        private void Flesh(float dt, ref MotionPose p)
        {
            _flesh ??= new FleshSprings(Rig, Math.Max(0.3f, Spec.HeadTopY > 0.1f ? Spec.HeadTopY / 0.8f : 1f));
            World ??= ToWorld;   // giữ sẵn 2 hàm để không cấp phát mỗi frame
            Model ??= ToModelDir;
            if (Track.Jumped) _flesh.Reset();
            if (_flesh.Any) _flesh.Step(dt, Flab, Scale, World, Model);
            Swing(dt, ref p);
        }

        /// <summary>Đuôi, tai chạy trễ theo đà (thú 4 chân ghi đè).</summary>
        protected virtual void Swing(float dt, ref MotionPose p) { }

        protected FleshSprings Springs => _flesh;

        /// <summary>Nằm ngửa: lăn thân bấy nhiêu độ (gần ngửa hẳn, hơi nghiêng cho camera thấy mặt).</summary>
        protected virtual float BellyRoll => HardBack ? 98f : Fit != null && Fit.HeadRadius > 1.5f * Fit.BellyY ? 122f : 165f;   // bé con chân ngắn, đầu to: ngửa hẳn thì đầu lún, nên nằm nghiêng ngửa

        /// <summary>Lưng / đầu có vây, vương miện: không lăn ngửa hẳn (ModelCatalog.HardBack).</summary>
        public bool HardBack;

        /// <summary>Nằm ngửa: 4 chân co lên cỡ này (model cứng co ít cho khỏi méo).</summary>
        protected virtual float BellyTuck => RigidMesh ? 0.45f : 0.8f;

        /// <summary>
        /// Dáng giữ lâu do vườn điều khiển (ngồi ghế, cong thân đuổi đuôi, nằm ngửa, nhồi đệm) — cộng sau các việc ngắn,
        /// trước dáng ngủ (ngủ thì tự đè lên).
        /// </summary>
        private void HeldPose(float m, ref MotionPose p)
        {
            float still = 1f - Clamp01(m * 2f);
            if (SitK > 0f)
            {
                p.Sit += SitK * still;
                p.TailCurl += 0.8f * SitK * still;
            }
            if (MathF.Abs(BendK) > 0.01f)
            {
                p.Bend += BendK;
                p.HeadYaw -= BendK * 0.8f;   // ngoái nhìn về phía đuôi
                p.HeadRoll -= BendK * 0.15f;
            }
            if (KneadK > 0f) KneadPose(KneadK, ref p);
            if (_lounge.Live) LoungePose(_lounge, ref p);
        }

        /// <summary>Mắt lim dim thêm chừng này (0..1) trong khung hình đang tính.</summary>
        protected void Doze(float shut) => _emoteShut = Math.Max(_emoteShut, shut);

        /// <summary>Dáng nằm chơi (thú 4 chân ghi đè cho 4 chân khua, thân uốn).</summary>
        protected virtual void LoungePose(LoungeMove l, ref MotionPose p)
        {
            p.Lie += l.Down;
            p.EarBack += (l.OnSide ? 0.5f : 0.15f) * l.Over;
            p.TailCurl += 0.4f * l.Over;
            if (l.OnSide)   // nằm vật ra: đầu gục, mắt lim dim
            {
                p.HeadPitch += 14f * l.Over;
                p.RollSide += 28f * l.Over;
                _emoteShut = Math.Max(_emoteShut, 0.7f * l.Over);
                return;
            }
            p.Belly += l.Over;
            p.HeadRoll -= 28f * l.Over;   // ngửa ra mà đầu nghiêng nhìn bạn
            p.HeadPitch -= 10f * l.Over;
        }

        /// <summary>Nhồi đệm (mặc định: hạ người, đầu gật nhẹ); mèo ghi đè cho 2 chân trước giẫm so le.</summary>
        protected virtual void KneadPose(float k, ref MotionPose p)
        {
            p.Crouch += 0.3f * k;
            p.HeadPitch += MathF.Sin(Clock * 5f) * 3f * k;
        }

        /// <summary>Có việc cần bay lên (vd tập tính xòe cánh của chim, chiêu bay vút lên).</summary>
        protected virtual bool WantsAir() => false;

        /// <summary>Các việc đang làm cộng vào tư thế (dùng chung khung giờ, dáng theo loài).</summary>
        private void Actions(float dt, float m, ref MotionPose p)
        {
            if (BatheT >= 0f)   // tắm: lắc mình rũ nước
            {
                BatheT += dt / 2.4f;
                float k = 1f - Clamp01(BatheT);
                BathePose(BatheT, k, ref p);
                if (BatheT >= 1f) BatheT = -1f;
            }
            if (EatT >= 0f)
            {
                EatT += dt / 1.6f;
                EatPose(Clamp01(EatT), ref p);
                if (EatT >= 1f) EatT = -1f;
            }
            if (RefuseT >= 0f)   // lắc đầu từ chối
            {
                RefuseT += dt / 0.7f;
                p.HeadYaw += MathF.Sin(RefuseT * Pi * 6f) * 28f * (1f - Clamp01(RefuseT));
                p.EarBack += 0.4f * Bell(Clamp01(RefuseT));
                if (RefuseT >= 1f) RefuseT = -1f;
            }
            if (CryT >= 0f)
            {
                CryT += dt / 0.8f;
                CryPose(Bell(Clamp01(CryT)), ref p);
                if (CryT >= 1f) CryT = -1f;
            }
            if (YawnT >= 0f)
            {
                YawnT += dt / 1.3f;
                YawnPose(Bell(Clamp01(YawnT)), ref p);
                if (YawnT >= 1f) YawnT = -1f;
            }
            if (TrainT >= 0f)   // tập: ra đòn nhanh liên tục vào hình nộm theo kiểu đòn nhanh của loài
            {
                TrainT += dt / TrainSeconds;
                float beat = Frac(TrainT * TrainSeconds * 1.1f);
                float env = Hold(Clamp01(TrainT), 0.08f, 0.92f);
                AttackPhase(Def.Quick, beat, env, ref p);
                if (TrainT >= 1f) TrainT = -1f;
            }
            if (AtkT >= 0f)
            {
                AtkT += dt;
                float u = Clamp01(AtkT / AtkWindup), after = AtkT - AtkWindup;
                float rec = after <= AtkHold ? 0f : Clamp01((after - AtkHold) / 0.3f);
                if (rec >= 1f) AtkT = -1f;
                else
                {
                    float ant = after < 0f ? Clamp01(u / 0.7f) * (u < 0.85f ? 1f : Clamp01((1f - u) / 0.15f)) : 0f;
                    float hit = after < 0f ? Clamp01((u - 0.8f) / 0.2f) : 1f - rec;
                    AttackPose(AtkMotion, new AttackClock(u, after, AtkHold, rec, ant, hit, AtkWindup), ref p);
                }
            }
            if (GuardK > 0f) GuardPose(GuardK, ref p);
            if (TrickT >= 0f)
            {
                TrickT += dt / TrickCurves.Seconds(Trick);
                TrickPose(Trick, Clamp01(TrickT), ref p);
                if (TrickT >= 1f) TrickT = -1f;
            }
            if (EmoteT >= 0f)
            {
                if (Sleep) EmoteT = -1f;
                else
                {
                    EmoteT += dt / Math.Max(0.1f, EmoteSeconds > 0f ? EmoteSeconds : PetEmotes.Seconds(Emote));
                    EmotePose(Emote, Clamp01(EmoteT), m, ref p);
                    if (EmoteT >= 1f) EmoteT = -1f;
                }
            }

            // tập tính lúc rảnh
            if (ActT < 0f && !Busy && !OnFloor && !_lounge.Wanted && _after == null && !Sleep && !Bathing && m < 0.05f && Hover < 0.02f && Def.Idles != null && Def.Idles.Length > 0 && (NextAct -= dt) <= 0f)
            {
                PlayIdle(IdleTaste?.Invoke(Rnd.NextDouble()) ?? Def.Idles[Rnd.Next(Def.Idles.Length)], 2.4f + (float)Rnd.NextDouble() * 1.8f);
                NextAct = (6f + (float)Rnd.NextDouble() * 7f) * IdleRest;
            }
            if (ActT >= 0f)
            {
                if (Busy || Sleep || m > 0.2f || SwimBlend > 0.3f) ActT = -1f;
                else
                {
                    ActT += dt / ActSeconds;
                    IdlePose(Act, Clamp01(ActT), ref p);
                    if (ActT >= 1f) ActT = -1f;
                }
            }
        }

        /// <summary>Nhìn theo điểm: đầu quay (giới hạn theo loài), mắt nhìn trước.</summary>
        private void LookPose(float dt, ref MotionPose p)
        {
            float targetYaw = 0f, targetPitch = 0f;
            if (LookAt.HasValue && SleepBlend < 0.5f)
            {
                Vector3 local = LookAt.Value;
                float headY = (Spec.HeadCenter.Y + 0.02f) * Scale;
                targetYaw = Clamp(MathF.Atan2(local.X, local.Z) / Deg, -70f, 70f);
                targetPitch = Clamp(-MathF.Atan2(local.Y - headY, new Vector2(local.X, local.Z).Length()) / Deg, -30f, 30f);
            }
            if (HasWeight && SleepBlend < 0.5f)   // đang xoay người: đầu quay tới trước, thân theo sau
            {
                float lag = Track.Lag;
                targetYaw = LookAt.HasValue ? Clamp(targetYaw + lag, -78f, 78f) : Clamp(lag * 1.1f, -62f, 62f);
            }
            float rate = HeadSnap ? 14f : HasWeight && Math.Abs(Track.Lag) > 8f ? 13f : 6f;
            LookYaw = Damp(LookYaw, targetYaw, rate, dt);
            LookPitch = Damp(LookPitch, targetPitch, rate, dt);
            float free = 1f - 0.75f * _lounge.Over;   // đang ngửa: đầu gối lên đất, chỉ nghiêng nhẹ theo chứ không vặn cổ
            p.HeadYaw += LookYaw * free;
            p.HeadPitch += LookPitch * 0.7f * free;
        }

        /// <summary>Chim: đầu quay giật nhanh từng nhịp.</summary>
        protected virtual bool HeadSnap => false;

        private void Blink(float dt)
        {
            // vui = nảy bước + được vuốt; buồn ngủ = mắt lim dim + lảo đảo; nhìn chủ = ngoái nhìn người chơi hoặc đang được vuốt
            Blinks.Content = Clamp01(Mood.Bounce + Petted * 0.8f);
            Blinks.Sleepy = Clamp01(Math.Max((1f - Clamp01(LookEyeOpen)) * 1.6f, Mood.Sway));
            Blinks.AtOwner = OwnerGaze || Petted > 0.35f;
            Blinks.Paused = Sleep || SleepBlend > 0.5f || _emoteShut > 0.5f;
            Blinks.Update(dt);
            float blink = Blinks.Shut;
            float open = Sleep ? 0f : Clamp01(LookEyeOpen) * (1f - 0.75f * Petted) * (1f - blink) * (1f - _emoteShut);
            EyeOpen = Lerp(open, 0f, SleepBlend);
        }

        /// <summary>Tai giật nhẹ ngẫu nhiên: trả góc giật (độ) cho tai bên `side` (−1 trái / +1 phải).</summary>
        protected float EarFlick(float dt, float side)
        {
            if (side < 0f)
            {
                if (EarFlickT < 0f && (EarFlickTimer -= dt) <= 0f)
                {
                    EarFlickT = 0f;
                    EarFlickSide = Rnd.Next(2) == 0 ? -1 : 1;
                    EarFlickTimer = 3f + (float)Rnd.NextDouble() * 5f;
                }
                if (EarFlickT >= 0f)
                {
                    EarFlickT += dt / 0.3f;
                    if (EarFlickT >= 1f) EarFlickT = -1f;
                }
            }
            return EarFlickT >= 0f && EarFlickSide == (int)side ? MathF.Sin(Clamp01(EarFlickT) * Pi * 2f) * 18f : 0f;
        }

        // ================================================================ dáng theo loài (mặc định dùng chung, họ loài ghi đè)

        /// <summary>Đi / chạy / bay / trườn: tư thế theo nhịp bước (m = mức đang đi 0..1).</summary>
        protected abstract void Locomotion(float dt, float m, ref MotionPose p);

        /// <summary>Đổi tư thế ra xương: đặt Rig.Local / Rig.Offset (đã Reset), cha trước con.</summary>
        protected abstract void Solve(float dt, float m, ref MotionPose p);

        /// <summary>Dáng ra đòn theo kiểu đòn ở mốc thời gian `c`.</summary>
        protected abstract void AttackPose(AttackMotion motion, AttackClock c, ref MotionPose p);

        /// <summary>Đòn tập (lặp): `beat` = 0..1 trong 1 nhát, env = mức đang tập.</summary>
        protected virtual void AttackPhase(AttackMotion motion, float beat, float env, ref MotionPose p)
        {
            float ant = Clamp01(beat / 0.6f) * env, hit = Bell(Clamp01((beat - 0.55f) / 0.45f)) * env;
            AttackPose(motion, new AttackClock(beat, -1f, 0f, 0f, ant * (1f - hit), hit, 0.4f), ref p);
        }

        protected abstract void GuardPose(float g, ref MotionPose p);

        protected abstract void IdlePose(IdleAct act, float t, ref MotionPose p);

        protected abstract void SleepPose(float k, ref MotionPose p);

        protected abstract void TrickPose(TrickKind kind, float t, ref MotionPose p);

        protected virtual void EatPose(float t, ref MotionPose p)
        {
            float bell = Bell(t);
            p.HeadPitch += 30f * bell;
            p.NeckReach += 0.25f * bell;
            p.Jaw += MathF.Abs(MathF.Sin(t * Pi * 8f)) * 16f * bell;
        }

        protected virtual void BathePose(float t, float k, ref MotionPose p)
        {
            p.BodyRoll += MathF.Sin(t * 45f) * 14f * k;
            p.HeadRoll += MathF.Sin(t * 45f + 0.6f) * 18f * k;
            p.Wing = Math.Max(p.Wing, 0.5f * k);
            p.Puff = Math.Max(p.Puff, 0.6f * k);
        }

        /// <summary>
        /// Bơi (Phase 21.5, s = 0..1): ngẩng mặt khỏi mặt nước, ngực ngửa nhẹ, tai cụp ra sau cho khỏi vào nước, 4 chân nhấc khỏi đáy
        /// quạt nước luân phiên (trước chéo sau), đuôi duỗi thẳng ra sau làm bánh lái, cánh khép sát thân.
        /// </summary>
        protected virtual void SwimPose(float s, float m, ref MotionPose p)
        {
            float stroke = Clock * 6.5f;
            float a = MathF.Sin(stroke), b = MathF.Sin(stroke + Pi);
            p.HeadPitch -= 18f * s;
            p.NeckRaise += 0.3f * s;
            p.BodyPitch -= 8f * s;
            p.EarBack += 0.35f * s;
            p.Crouch *= 1f - s;
            p.LiftFL = Math.Max(p.LiftFL, s);
            p.LiftFR = Math.Max(p.LiftFR, s);
            p.LiftBL = Math.Max(p.LiftBL, 0.8f * s);
            p.LiftBR = Math.Max(p.LiftBR, 0.8f * s);
            p.PawFL += new Vector3(0f, 0.03f * a, 0.07f * a) * s;
            p.PawFR += new Vector3(0f, 0.03f * b, 0.07f * b) * s;
            p.PawBL += new Vector3(0f, 0.02f * b, -0.05f * b) * s;
            p.PawBR += new Vector3(0f, 0.02f * a, -0.05f * a) * s;
            p.TailWag *= 1f - 0.7f * s;
            p.TailLift -= 6f * s;
            p.WingFold = Math.Max(p.WingFold, s);
            p.Wing *= 1f - s;
        }

        protected virtual void CryPose(float s, ref MotionPose p)
        {
            p.HeadPitch -= s * 25f;
            p.Jaw += s * 28f;
        }

        protected virtual void YawnPose(float s, ref MotionPose p)
        {
            p.HeadPitch -= s * 20f;
            p.Jaw += s * 36f;
            p.EarBack += s * 0.4f;
        }

        protected virtual void PettedPose(float k, ref MotionPose p)
        {
            float nuzzle = MathF.Sin(Clock * 1.6f) * 14f * k;
            p.HeadRoll += nuzzle;
            p.HeadPitch -= k * 6f;
            p.EarBack += k * 0.5f;
            p.TailWag += k * 0.8f;
            p.BodyRoll += nuzzle * 0.15f;
        }

        /// <summary>
        /// Phase 24: dáng theo cảm xúc cộng lên dáng đi / đứng. Ủ rũ: đầu cúi, cổ hạ, tai cụp, đuôi buông, người hơi khom.
        /// Tung tăng: đầu ngẩng, tai vểnh, đuôi dựng, bước nảy. Lảo đảo: thân + đầu nghiêng qua lại chậm. Nghiêng người vào khúc cua.
        /// </summary>
        protected virtual void MoodPose(float m, ref MotionPose p)
        {
            float s = Clamp01(Mood.Slump), b = Clamp01(Mood.Bounce) * (1f - s), w = Clamp01(Mood.Sway);
            if (s <= 0f && b <= 0f && w <= 0f && Math.Abs(Mood.Lean) < 1e-3f) return;
            float awake = 1f - SleepBlend;
            p.HeadPitch += (17f * s - 6f * b) * awake;
            p.NeckRaise += (-0.28f * s + 0.12f * b) * awake;
            p.EarBack += (0.55f * s - 0.3f * b) * awake;
            p.TailLift += (-16f * s + 18f * b) * awake;
            p.TailWag += 0.5f * b * awake;
            p.Crouch += 0.12f * s * awake;
            p.Leap += MathF.Abs(MathF.Sin(Clock * Pi * 2.6f)) * 0.035f * b * m * (1f - Clamp01(Supple));   // bước nảy tưng tưng (dáng dẻo nảy theo đúng nhịp chân: QuadMotion.Flow)
            p.BodyRoll += (MathF.Sin(Clock * 2.3f) * 7f * w + Clamp(Mood.Lean, -1f, 1f) * 8f * m) * awake;
            p.HeadRoll += MathF.Sin(Clock * 2.3f + 0.8f) * 9f * w * awake;
        }

        /// <summary>
        /// Phase 24: cử chỉ nói nhu cầu (t = 0..1). Bản chung chỉ dùng đầu / tai / đuôi / ngồi / nằm; thú 4 chân thêm chân (gãi bằng chân sau).
        /// </summary>
        protected virtual void EmotePose(PetEmote e, float t, float m, ref MotionPose p)
        {
            float bell = Bell(t), hold = Hold(t, 0.15f, 0.85f);
            switch (e)
            {
                case PetEmote.Rumble:   // bụng sôi: bụng rung rung, cúi ngoái nhìn bụng, tai cụp nhẹ
                    p.HeadPitch += 38f * bell;
                    p.HeadYaw += 45f * bell;
                    p.Crouch += 0.12f * bell;
                    p.Squash += MathF.Sin(t * 70f) * 0.04f * bell;
                    p.BodyRoll += MathF.Sin(t * 52f) * 3f * bell;
                    p.EarBack += 0.35f * bell;
                    break;
                case PetEmote.LickLips:   // liếm mép 2 lần, nghiêng đầu
                    p.Jaw += MathF.Abs(MathF.Sin(t * Pi * 4f)) * 22f * bell;
                    p.HeadRoll += 16f * bell;
                    p.HeadPitch -= 6f * bell;
                    break;
                case PetEmote.Sigh:   // hít vào (ngực phồng, đầu ngẩng) rồi thở dài (người xẹp, đầu gục, tai cụp)
                {
                    float inhale = Bell(Clamp01(t / 0.45f));
                    float exhale = Smooth(0.4f, 0.65f, t) * (1f - Smooth(0.85f, 1f, t));
                    p.Squash += 0.05f * inhale - 0.04f * exhale;
                    p.HeadPitch += -10f * inhale + 28f * exhale;
                    p.EarBack += 0.9f * exhale;
                    p.TailLift -= 14f * exhale;
                    p.Jaw += 7f * exhale;
                    _emoteShut = Math.Max(_emoteShut, 0.5f * exhale);
                    break;
                }
                case PetEmote.SadSit:   // ngồi bệt, đầu cúi gằm, tai cụp hẳn, đuôi buông
                    p.Sit += hold;
                    p.HeadPitch += 26f * hold;
                    p.EarBack += 0.9f * hold;
                    p.TailLift -= 18f * hold;
                    p.TailCurl += 0.3f * hold;
                    _emoteShut = Math.Max(_emoteShut, 0.35f * hold);
                    break;
                case PetEmote.Scratch:   // ngồi, ngoái đầu, gãi (chân sau: thú 4 chân tự cộng)
                    p.Sit += 0.8f * hold;
                    p.HeadYaw += 32f * hold;
                    p.HeadPitch += 12f * hold + MathF.Sin(t * 55f) * 2f * hold;
                    p.HeadRoll += 16f * hold;
                    p.BodyRoll += 5f * hold;
                    _emoteShut = Math.Max(_emoteShut, 0.6f * hold);   // gãi đã ngứa: nheo mắt
                    break;
                case PetEmote.ShakeOff:   // lắc mình rũ bụi (nhanh hơn rũ nước)
                {
                    float k = 1f - t;
                    p.BodyRoll += MathF.Sin(t * 52f) * 16f * k;
                    p.HeadRoll += MathF.Sin(t * 52f + 0.6f) * 20f * k;
                    p.Puff = Math.Max(p.Puff, 0.6f * k);
                    p.EarBack += 0.3f * bell;
                    break;
                }
                case PetEmote.NodOff:   // gà gật: đầu gục dần, mắt díp, rồi giật mình ngẩng lên
                {
                    float drop = Smooth(0f, 0.7f, t) * (1f - Smooth(0.72f, 0.8f, t));
                    float jerk = Bell(Clamp01((t - 0.72f) / 0.22f));
                    p.HeadPitch += 40f * drop - 14f * jerk;
                    p.NeckRaise -= 0.32f * drop;
                    p.EarBack += 0.6f * drop - 0.3f * jerk;
                    p.Crouch += 0.15f * drop;
                    _emoteShut = Math.Max(_emoteShut, drop);
                    break;
                }
                case PetEmote.ButtWiggle:   // khom thấp, ngực sát đất, lắc mông, mắt dán vào mục tiêu
                {
                    float c = Hold(t, 0.28f, 0.8f);
                    p.Crouch += 0.45f * c;
                    p.BodyPitch += 6f * c;
                    p.Wiggle += MathF.Sin(t * 24f) * 11f * c;
                    p.HeadPitch -= 4f * c;
                    p.NeckReach += 0.3f * c;
                    p.TailWag += 0.8f * c;
                    p.TailLift -= 6f * c;
                    p.EarBack -= 0.3f * c;
                    break;
                }
                case PetEmote.Content:   // no nê: ngồi ưỡn bụng, mắt híp, đuôi quấn vẫy nhẹ
                    p.Sit += hold;
                    p.HeadPitch -= 10f * hold;
                    p.Squash += 0.03f * hold;
                    p.TailCurl += 0.6f * hold;
                    p.TailWag += 0.5f * hold;
                    _emoteShut = Math.Max(_emoteShut, 0.75f * hold);
                    break;
                case PetEmote.PawBat:   // vờn bóng: hạ ngực êm, đầu cúi theo chân, nghiêng về phía chân khều, đuôi phe phẩy (chân do thân 4 chân lo)
                {
                    float c = Hold(t, 0.25f, 0.75f);
                    float side = PawLeft ? -1f : 1f;
                    float contact = PetEmotes.PawBatContact;
                    float strike = Smooth(contact - 0.24f, contact, t) * (1f - Smooth(contact, contact + 0.36f, t));
                    p.Crouch += 0.16f * c + 0.06f * strike;
                    p.BodyPitch += 3f * c + 2f * strike;
                    p.HeadPitch += 9f * c + 6f * strike;
                    p.HeadYaw += side * 7f * c;
                    p.HeadRoll += side * 5f * c;
                    p.NeckReach += 0.12f * c;
                    p.EarBack -= 0.3f * c;
                    p.TailWag += 0.35f * c;
                    break;
                }
                case PetEmote.SwipeRight:
                case PetEmote.SwipeLeft:   // cào (Phase 25): nhổm ngực, xoay thân theo nhát cào, đầu đẩy tới, tai cụp, há miệng gầm
                {
                    SwipeMotion.At(t, out float raise, out float strike, out float settle);
                    float k = 1f - settle, side = PawLeft ? -1f : 1f;
                    p.BodyPitch += (-8f * raise + 16f * strike) * k;
                    p.BodyRoll += side * (7f * raise - 5f * strike) * k;
                    p.HeadPitch += (-10f * raise + 16f * strike) * k;
                    p.HeadYaw += side * -6f * strike * k;
                    p.NeckReach += 0.3f * strike * k;
                    p.EarBack += 0.55f * Math.Max(raise, strike) * k;
                    p.Jaw += 22f * raise * k;
                    p.TailWag += 1.2f * raise * k;
                    break;
                }
                case PetEmote.Dizzy:   // chóng mặt: đầu + thân lảo đảo
                {
                    float k = (1f - t) * Smooth(0f, 0.18f, t);
                    p.HeadRoll += MathF.Sin(t * 14f) * 22f * k;
                    p.BodyRoll += MathF.Sin(t * 14f + 1f) * 8f * k;
                    p.HeadYaw += MathF.Sin(t * 9f) * 18f * k;
                    _emoteShut = Math.Max(_emoteShut, 0.4f * k);
                    break;
                }
            }
        }

        // ================================================================ tiện ích

        /// <summary>Mốc thời gian của 1 đòn: u = 0..1 thời gian lấy đà, after = giây sau lúc chạm (âm = chưa chạm), rec = 0..1 thu về,
        /// ant = mức lấy đà (lên tới 70% thời gian, giữ, bung ra), hit = mức bung đòn (bật ra cuối lúc lấy đà, giữ khi phun / nhiều nhát, thu về).</summary>
        protected readonly struct AttackClock
        {
            public readonly float U, After, Hold, Rec, Ant, Hit, Windup;

            public AttackClock(float u, float after, float hold, float rec, float ant, float hit, float windup)
            {
                U = u;
                After = after;
                Hold = hold;
                Rec = rec;
                Ant = ant;
                Hit = hit;
                Windup = windup;
            }

            /// <summary>Giây kể từ lúc bắt đầu ra đòn.</summary>
            public float T => U * Windup + Math.Max(0f, After);

            /// <summary>Còn đang trước lúc chạm.</summary>
            public bool Before => After < 0f;

            /// <summary>Đường cong 0 → 1 → 0 chạy từ mốc a tới mốc b (tính theo phần của thời gian lấy đà, có thể &gt; 1 = sau lúc chạm).</summary>
            public float Arc(float a, float b) => Bell(Clamp01((T / Math.Max(0.05f, Windup) - a) / (b - a)));
        }

        protected float Rand(float a, float b) => a + (float)Rnd.NextDouble() * (b - a);
    }
}
