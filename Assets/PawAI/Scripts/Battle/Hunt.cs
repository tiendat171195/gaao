using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Quái rừng của Săn quái (Phase 9.2). 5 loại thường + 5 trùm (mỗi vùng 1 trùm).</summary>
    public enum MonsterKind
    {
        Slime = 0, Bat = 1, Mushroom = 2, Boar = 3, Golem = 4,
        KingSlime = 5, MushroomKing = 6, StoneGolem = 7, BoarChief = 8, CrystalGolem = 9,
    }

    /// <summary>
    /// Kiểu đòn của quái: cắn (vòng đỏ nhỏ trước mặt) / đập đất (vòng đỏ to quanh thân) / bắn từ xa (vệt đỏ) / lao húc (vệt đỏ rộng).
    /// Chiêu riêng của trùm (từ nửa máu thứ 2, Phase 24): nhảy đè (vòng đỏ ngay chỗ bé đứng, trùm nhảy tới đè) /
    /// mưa đá - bào tử (nhiều vòng đỏ rải quanh bé, rơi cùng lúc) / phá vây (chỉ Leo tháp: bị dồn sát viền thì nổ sóng đẩy bé ra).
    /// </summary>
    public enum MonsterMove { Melee = 0, Smash = 1, Ranged = 2, Charge = 3, Leap = 4, Rain = 5, Burst = 6 }

    /// <summary>1 kiểu đòn của quái. Trước khi đánh quái "lấy đà" Windup giây, vẽ vùng đỏ dưới đất để người chơi kịp chạy ra.</summary>
    public sealed class MonsterAttackDef
    {
        public MonsterMove Move;

        /// <summary>Khoảng cách (mép thân tới mép thân, m) thì bắt đầu đánh. Bắn: tầm bắn. Lao húc: lao khi bé trong tầm này.</summary>
        public float Range;

        /// <summary>Đập đất: trúng mọi thứ cách tâm quái ≤ Radius (m).</summary>
        public float Radius;

        public float Windup, Recover, Cooldown;

        /// <summary>Sức đòn (nhân vào công thức sát thương).</summary>
        public float Power = 1f;

        /// <summary>Bắn: tốc độ đạn (m/s), số viên 1 loạt, cách nhau bao giây; đạn sát đất (sóng đất) thì Low.</summary>
        public float ShotSpeed;
        public int Shots = 1;
        public float ShotGap = 0.25f;
        public bool LowShot;

        /// <summary>Lao húc: tốc độ lao (m/s). Lao xong quái bị choáng Recover giây (lúc đó đánh dễ).</summary>
        public float ChargeSpeed;

        /// <summary>Mưa đá / bào tử: số vòng đỏ (1 vòng luôn ngay chỗ bé), rải trong bán kính Spread quanh bé.</summary>
        public int Zones = 1;
        public float Spread;
    }

    /// <summary>Thông số 1 loại quái. Máu / công / thủ = chỉ số thú chuẩn của giai đoạn vùng × hệ số ở đây.</summary>
    public sealed class MonsterDef
    {
        public MonsterKind Kind;
        public string Name;
        public bool Boss;
        public float Hp, Atk, Def;

        /// <summary>Tốc độ đi (m/s), nửa bề ngang thân (m), bay cao bao nhiêu (0 = đi đất).</summary>
        public float Speed, Size, Flying;

        /// <summary>Quái bắn: đứng cách bé chừng này (m) mà bắn, bé lại gần thì lùi.</summary>
        public float KeepDistance;

        public MonsterAttackDef Primary;

        /// <summary>Đòn phụ (có thể null): dùng khi đòn chính không hợp (bé đứng quá gần / quá xa).</summary>
        public MonsterAttackDef Secondary;

        /// <summary>Đang lấy đà mà bị đánh trúng thì khựng, mất đòn (quái nhỏ). Trùm thì không.</summary>
        public bool Interruptible = true;

        /// <summary>Trùm gọi thêm quái: loại nào, mỗi bao giây, mỗi lần mấy con, tối đa bao nhiêu con cùng lúc.</summary>
        public MonsterKind Summon;
        public float SummonEvery;
        public int SummonCount;
        public int SummonCap;

        /// <summary>Trùm: chiêu riêng mở ở giai đoạn 2 (còn ≤ PhaseTwoBelow máu), dùng mỗi SpecialCooldown giây (null = không có).</summary>
        public MonsterAttackDef Special;

        /// <summary>Khắc hệ (Phase 24): đòn hệ này đánh đau hơn (×WeakMultiplier) / hệ này đánh nhẹ đi (×ResistMultiplier). None = không.</summary>
        public BattleElement Weak, Resist;

        /// <summary>Cùng con quái này nhưng có thêm đòn với xa; đòn gần cũ thành đòn phụ (G70 vẽ đường săn).</summary>
        public MonsterDef WithReach(MonsterAttackDef reach)
        {
            var d = (MonsterDef)MemberwiseClone();
            d.Secondary = Primary;
            d.Primary = reach;
            return d;
        }

        /// <summary>Cùng con quái này nhưng sợ / kháng hệ khác (trùm tháp mặc áo khác), sách quái giữ nguyên. Không đổi gì thì trả chính nó.</summary>
        public MonsterDef With(BattleElement weak, BattleElement resist)
        {
            if (weak == Weak && resist == Resist) return this;
            var d = (MonsterDef)MemberwiseClone();
            d.Weak = weak;
            d.Resist = resist;
            return d;
        }
    }

    /// <summary>Sách quái: thông số cố định của từng loại (chỉnh ở đây). Tên tiếng Việt hiện trên HUD.</summary>
    public static class MonsterBook
    {
        private static readonly MonsterDef[] Defs =
        {
            new MonsterDef
            {
                Kind = MonsterKind.Slime, Name = "Chất Nhờn", Weak = BattleElement.Fire, Resist = BattleElement.Water, Hp = 0.4f, Atk = 0.8f, Def = 0.6f, Speed = 1.3f, Size = 0.32f,
                Primary = new MonsterAttackDef { Move = MonsterMove.Melee, Range = 0.35f, Windup = 0.6f, Recover = 0.35f, Cooldown = 1.3f, Power = 3f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.Bat, Name = "Dơi Rừng", Weak = BattleElement.Light, Resist = BattleElement.Shadow, Hp = 0.22f, Atk = 0.7f, Def = 0.4f, Speed = 2.6f, Size = 0.25f, Flying = 1.2f,
                Primary = new MonsterAttackDef { Move = MonsterMove.Melee, Range = 0.3f, Windup = 0.45f, Recover = 0.3f, Cooldown = 1.1f, Power = 2.4f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.Mushroom, Name = "Nấm Độc", Weak = BattleElement.Shadow, Resist = BattleElement.Light, Hp = 0.34f, Atk = 0.8f, Def = 0.7f, Speed = 0.8f, Size = 0.33f, KeepDistance = 3.4f,
                Primary = new MonsterAttackDef { Move = MonsterMove.Ranged, Range = 4.6f, Windup = 0.7f, Recover = 0.4f, Cooldown = 2.6f, Power = 2.8f, ShotSpeed = 5f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Melee, Range = 0.35f, Windup = 0.55f, Recover = 0.4f, Cooldown = 1.6f, Power = 2.2f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.Boar, Name = "Heo Rừng", Weak = BattleElement.Water, Resist = BattleElement.Fire, Hp = 0.7f, Atk = 1f, Def = 0.9f, Speed = 1.1f, Size = 0.45f,
                Primary = new MonsterAttackDef { Move = MonsterMove.Charge, Range = 5.5f, Windup = 0.85f, Recover = 1.1f, Cooldown = 2.4f, Power = 4f, ChargeSpeed = 7.5f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Melee, Range = 0.4f, Windup = 0.6f, Recover = 0.4f, Cooldown = 1.5f, Power = 2.8f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.Golem, Name = "Đá Rêu", Weak = BattleElement.Water, Resist = BattleElement.Fire, Hp = 1f, Atk = 1f, Def = 1.3f, Speed = 0.65f, Size = 0.5f,
                Primary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.7f, Radius = 1.7f, Windup = 0.95f, Recover = 0.5f, Cooldown = 2.4f, Power = 3.8f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.KingSlime, Name = "Vua Chất Nhờn", Boss = true, Weak = BattleElement.Fire, Resist = BattleElement.Water, Hp = 3.3f, Atk = 1f, Def = 0.9f, Speed = 0.9f, Size = 0.85f,
                Interruptible = false, Summon = MonsterKind.Slime, SummonEvery = 11f, SummonCount = 2, SummonCap = 3,
                Primary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.8f, Radius = 1.9f, Windup = 1.05f, Recover = 0.9f, Cooldown = 2.8f, Power = 3.8f },
                Special = new MonsterAttackDef { Move = MonsterMove.Leap, Range = 7f, Radius = 1.6f, Windup = 1.15f, Recover = 1.2f, Cooldown = 7f, Power = 4.4f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.MushroomKing, Name = "Chúa Nấm", Boss = true, Weak = BattleElement.Shadow, Resist = BattleElement.Light, Hp = 3.2f, Atk = 1f, Def = 1f, Speed = 0.7f, Size = 0.8f, KeepDistance = 4f,
                Interruptible = false, Summon = MonsterKind.Mushroom, SummonEvery = 12f, SummonCount = 1, SummonCap = 2,
                Primary = new MonsterAttackDef { Move = MonsterMove.Ranged, Range = 6f, Windup = 0.8f, Recover = 0.5f, Cooldown = 3f, Power = 2.8f, ShotSpeed = 5.5f, Shots = 3, ShotGap = 0.3f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.7f, Radius = 2f, Windup = 0.85f, Recover = 0.6f, Cooldown = 2f, Power = 3.8f },
                Special = new MonsterAttackDef { Move = MonsterMove.Rain, Range = 9f, Radius = 1.05f, Windup = 1.2f, Recover = 0.7f, Cooldown = 7.5f, Power = 3.2f, Zones = 5, Spread = 2.6f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.StoneGolem, Name = "Người Đá Sương", Boss = true, Weak = BattleElement.Steel, Resist = BattleElement.Water, Hp = 3.7f, Atk = 1f, Def = 1.3f, Speed = 0.6f, Size = 0.9f,
                Interruptible = false,
                Primary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.9f, Radius = 2.6f, Windup = 1.1f, Recover = 0.8f, Cooldown = 2.6f, Power = 4.6f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Ranged, Range = 7f, Windup = 0.9f, Recover = 0.6f, Cooldown = 3.2f, Power = 3.2f, ShotSpeed = 6f, LowShot = true },
                Special = new MonsterAttackDef { Move = MonsterMove.Rain, Range = 9f, Radius = 1.25f, Windup = 1.25f, Recover = 0.8f, Cooldown = 7.5f, Power = 3.8f, Zones = 4, Spread = 2.8f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.BoarChief, Name = "Heo Lửa Đầu Đàn", Boss = true, Weak = BattleElement.Water, Resist = BattleElement.Fire, Hp = 3.3f, Atk = 1f, Def = 1.1f, Speed = 1f, Size = 0.85f,
                Interruptible = false, Summon = MonsterKind.Boar, SummonEvery = 14f, SummonCount = 1, SummonCap = 1,
                Primary = new MonsterAttackDef { Move = MonsterMove.Charge, Range = 7f, Windup = 0.8f, Recover = 1.2f, Cooldown = 2.6f, Power = 4.6f, ChargeSpeed = 8.5f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.8f, Radius = 2.1f, Windup = 0.9f, Recover = 0.6f, Cooldown = 2.2f, Power = 4f },
                Special = new MonsterAttackDef { Move = MonsterMove.Leap, Range = 7f, Radius = 1.8f, Windup = 1f, Recover = 1.2f, Cooldown = 7f, Power = 4.8f },
            },
            new MonsterDef
            {
                Kind = MonsterKind.CrystalGolem, Name = "Người Đá Pha Lê", Boss = true, Weak = BattleElement.Shadow, Resist = BattleElement.Light, Hp = 3.7f, Atk = 1f, Def = 1.3f, Speed = 0.7f, Size = 0.9f,
                Interruptible = false, Summon = MonsterKind.Bat, SummonEvery = 11f, SummonCount = 2, SummonCap = 3,
                Primary = new MonsterAttackDef { Move = MonsterMove.Smash, Range = 0.9f, Radius = 2.4f, Windup = 1f, Recover = 0.7f, Cooldown = 2.4f, Power = 4.6f },
                Secondary = new MonsterAttackDef { Move = MonsterMove.Ranged, Range = 6.5f, Windup = 0.8f, Recover = 0.5f, Cooldown = 3f, Power = 3f, ShotSpeed = 6.5f, Shots = 2, ShotGap = 0.35f },
                Special = new MonsterAttackDef { Move = MonsterMove.Rain, Range = 9f, Radius = 1.2f, Windup = 1.1f, Recover = 0.7f, Cooldown = 7f, Power = 4f, Zones = 6, Spread = 3f },
            },
        };

        public static MonsterDef Get(MonsterKind kind) => Defs[(int)kind];

        public static IReadOnlyList<MonsterDef> All => Defs;
    }

    /// <summary>
    /// Số liệu Săn quái kiểu mới (Phase 11.3, GDD G21b) — chỉnh ở đây, không phải sửa code.
    /// Bãi rừng tròn nhìn từ trên xuống: kéo để chạy, đứng yên thì bé tự đánh; quái báo trước vùng đỏ rồi mới đánh.
    /// </summary>
    public sealed class HuntConfig
    {
        public float TickSeconds = 1f / 30f;

        /// <summary>Bán kính bãi rừng (m). Quái đi vào từ ngoài mép.</summary>
        public float ArenaRadius = 6f;
        public float HunterSize = 0.4f;

        /// <summary>Máu bé khi săn = HP chỉ số × bấy nhiêu (đánh nhiều quái nên dày máu hơn trận 1-1).</summary>
        public float HunterHpScale = 1.4f;

        /// <summary>Tốc độ chạy (m/s) khi kéo hết cỡ. Kéo nhẹ dưới StillBelow = đứng yên (tự đánh).</summary>
        public float MoveSpeed = 3.4f;
        public float StillBelow = 0.15f;

        /// <summary>Tự cắn khi quái sát bên (mép tới mép ≤ BiteReach). Quái trong LungeRange thì tự lao tới cào (Baby / chưa có hệ; có hệ thì tầm + tốc độ lao theo HuntMeleeDef).</summary>
        public float BiteReach = 0.55f;
        public float BitePower = 1.3f;
        public float BiteCooldown = 0.38f;
        public float BiteHitTime = 0.1f;
        public float LungeRange = 2.6f;
        public float LungeSpeed = 7.5f;
        public float LungeMaxTime = 0.45f;

        /// <summary>Cào Bóng (Bóng tối): quái xa hơn bấy nhiêu (mép tới mép) thì tan vào bóng, hiện sau lưng quái; gần hơn thì lao như thường.</summary>
        public float BlinkMin = 1.2f;

        public float CritMultiplier = 1.6f;

        /// <summary>Bị trúng đòn: khựng (không tự đánh) + không bị trúng thêm trong bấy nhiêu giây (tránh bị dồn chết 1 lúc).</summary>
        public float HurtTime = 0.2f;
        public float InvulnAfterHurt = 0.55f;

        /// <summary>Nộ (cho Tuyệt chiêu từ Adult).</summary>
        public float RageMax = 100f;
        public float RageOnHit = 2.5f;
        public float RageOnKill = 6f;
        public float RageOnHurt = 8f;
        public float RageOnDodge = 4f;

        /// <summary>Vùng đỏ báo đòn: cắn = vòng nhỏ trước mặt quái; bắn = vệt; lao húc = vệt rộng bằng thân.</summary>
        public float MeleeZone = 0.7f;
        public float ShotWidth = 0.6f;
        public float ShotRadius = 0.28f;

        /// <summary>Đòn trượt mà bé đứng sát vùng đỏ (cách mép ≤ DodgeNear) => tính 1 lần né (điểm Tốc độ + Nộ).</summary>
        public float DodgeNear = 1.2f;

        /// <summary>Bé đánh trúng quái nhỏ đang mới lấy đà (còn hơn bấy nhiêu phần) thì quái khựng, mất đòn.</summary>
        public float InterruptBefore = 0.5f;
        public float InterruptCooldown = 0.7f;

        /// <summary>Quái bị làm chậm: đi + lấy đà chậm còn bấy nhiêu phần.</summary>
        public float SlowFactor = 0.6f;

        /// <summary>Trùm còn dưới bấy nhiêu phần máu thì nổi giận (giai đoạn cuối, Phase 24: 1/3 máu): lấy đà nhanh hơn, ít nghỉ hơn, đi nhanh hơn.</summary>
        public float EnrageBelow = 0.33f;
        public float EnrageWindup = 0.8f;
        public float EnrageCooldown = 0.75f;
        public float EnrageSpeed = 1.2f;

        /// <summary>Nghỉ giữa 2 đợt quái; đợt đầu bắt đầu sau StartDelay giây.</summary>
        public float StartDelay = 1f;
        public float WaveBreak = 1.6f;

        /// <summary>An toàn: quá bấy nhiêu giây mà chưa xong thì tính thua.</summary>
        public float MaxSeconds = 300f;

        /// <summary>Điểm tập mỗi lần săn: mỗi quái hạ được + Sức mạnh, mỗi lần né sát vùng đỏ + Tốc độ (có trần mỗi lần săn).</summary>
        public float KillStrength = 0.4f;
        public float MaxStrengthPoints = 6f;
        public float DodgeSpeed = 0.5f;
        public float MaxSpeedPoints = 4f;

        // ---------------------------------------------------------------- Phase 24: săn vui hơn

        /// <summary>Chuỗi đòn: trúng liên tục (mỗi nhát cách nhau ≤ ComboWindow giây) thì +ComboStep sát thương mỗi nhát, tối đa ComboMax.
        /// Bị trúng đòn = mất chuỗi. Mỗi ComboMilestone nhát được thêm Nộ. Chuỗi dài nhất ≥ ComboStrengthAt thì thêm điểm Sức mạnh.</summary>
        public float ComboWindow = 2.4f;
        public float ComboStep = 0.01f;
        public float ComboMax = 0.25f;
        public int ComboMilestone = 10;
        public float RageOnComboMilestone = 8f;
        public int ComboStrengthAt = 20;
        public float ComboStrength = 0.8f;

        /// <summary>Né đẹp (đòn trượt sát vùng đỏ): trong CounterWindow giây, đòn kế của bé là Phản đòn — chắc chí mạng, ×CounterBonus.
        /// Mỗi lần phản đòn thêm CounterSpeed điểm Tốc độ (trong trần Tốc độ).</summary>
        public float CounterWindow = 1.6f;
        public float CounterBonus = 1.3f;
        public float CounterSpeed = 0.25f;

        // ---------------------------------------------------------------- G60: đánh theo tay (né, né chuẩn, đỡ đòn, vẽ ấn)

        /// <summary>Lướt né (vuốt nhanh 1 hướng): lao RollDistance m trong RollSeconds giây, không bị trúng đòn suốt lúc lướt.
        /// Có RollCharges lần, mỗi lần hồi lại sau RollRecharge giây.</summary>
        public float RollDistance = 2.4f;
        public float RollSeconds = 0.26f;
        public int RollCharges = 2;
        public float RollRecharge = 1.5f;

        /// <summary>Né chuẩn: đòn tới trong PerfectWindow giây đầu của cú lướt. Săn quái: quái chậm lại ×WitchScale trong WitchSeconds giây.
        /// 1vs1 / Leo tháp: đối thủ hở ExposeSeconds giây. Cả hai: đòn kế là phản đòn ×PerfectCounter.</summary>
        public float PerfectWindow = 0.2f;
        public float WitchSeconds = 1.6f;
        public float WitchScale = 0.3f;
        public float ExposeSeconds = 1.1f;
        public float PerfectCounter = 1.6f;
        public float RageOnPerfect = 10f;

        /// <summary>Đỡ đòn: chạm đúng lúc vùng đỏ lóe vàng (ParryWindow giây cuối trước khi đòn ra) và quái trong tầm (mép ≤ ParryReach):
        /// đòn bị hủy, quái choáng ParryStun giây (trùm / đầu đàn nửa thời gian), đòn kế phản đòn ×ParryCounter.
        /// Chạm hụt: ParryLock giây sau không đỡ được (không spam được).</summary>
        public float ParryWindow = 0.32f;
        public float ParryReach = 1.3f;
        public float ParryStun = 1.2f;
        public float ParryCounter = 2f;
        public float ParryLock = 0.5f;
        public float RageOnParry = 12f;

        /// <summary>Vẽ ấn chiêu: giống mẫu ≥ RunePerfect = "Hoàn hảo" ×RunePerfectPower; ≥ RuneGood = thường; dưới đó (vẫn nhận) = "Tạm" ×RuneRoughPower.</summary>
        public float RunePerfect = 0.9f;
        public float RuneGood = 0.82f;
        public float RunePerfectPower = 1.25f;
        public float RuneRoughPower = 0.85f;

        /// <summary>Vồ (nút đòn riêng của loài, mở từ Baby): nhảy tới quái trong PounceRange, không bị trúng đòn lúc bay.
        /// Quái đang "hở" (choáng, vừa lao húc xong, trùm bị phá thế, quái nhỏ còn ≤ OpenBelow máu) ăn ×OpenBonus.</summary>
        public float PounceRange = 3.6f;
        public float PounceSpeed = 13f;
        public float PounceRecover = 0.18f;
        public float OpenBonus = 1.8f;
        public float OpenBelow = 0.35f;

        /// <summary>Khắc hệ: đòn hệ trúng quái sợ hệ đó ×WeakMultiplier, quái kháng hệ đó ×ResistMultiplier (cắn / vồ không theo hệ).</summary>
        public float WeakMultiplier = 1.35f;
        public float ResistMultiplier = 0.7f;

        /// <summary>
        /// Chỉnh riêng theo hệ khi SĂN (chỉ số = BattleElement: None, Fire, Water, Light, Steel, Shadow). Bộ chiêu gốc ở HuntSkills dùng chung với 1vs1 / Leo tháp
        /// (DuelConfig có hệ số riêng), nên cân bằng săn chỉnh ở đây để không đụng PvP.
        /// 12/2026: Nước quá mạnh ở chương 2–3 (Màn nước khiên 25% + hồi 8%, Sóng thần hồi 15–20% phủ gần hết bãi) → khiên 18% + hồi 3%,
        /// Sóng thần bán kính ~4,2 m + hồi ~6–9%, Vòi nước (chiêu cấp 2) sức ×0,93 + chậm 2 giây.
        /// </summary>
        public float[] GuardShieldMul = { 1f, 1f, 0.72f, 1f, 1f, 1f };
        public float[] GuardHealMul = { 1f, 1f, 0.375f, 1f, 1f, 1f };
        public float[] UltimateHealMul = { 1f, 1f, 0.45f, 1f, 1f, 1f };
        public float[] UltimateRadiusMul = { 1f, 1f, 0.76f, 1f, 1f, 1f };
        public float[] BigSkillPowerMul = { 1f, 1f, 0.93f, 1f, 1f, 1f };
        public float[] SkillSlowMul = { 1f, 1f, 0.67f, 1f, 1f, 1f };

        /// <summary>Hệ số theo hệ (mảng ngắn / null = 1).</summary>
        public static float At(float[] table, BattleElement e)
        {
            int i = (int)e;
            return table != null && i >= 0 && i < table.Length ? table[i] : 1f;
        }

        /// <summary>Thế đứng của trùm / quái đầu đàn: đánh trúng thì đầy dần (đòn × PoisePerPower; khắc hệ, phản đòn, vồ đầy nhanh hơn),
        /// đầy PoiseMax thì bị phá thế: khựng StaggerSeconds giây, ăn ×StaggerBonus. Không bị đánh PoiseDecayAfter giây thì tụt PoiseDecay mỗi giây.</summary>
        public float PoiseMax = 100f;
        public float PoisePerPower = 4f;
        public float PoiseDecay = 6f;
        public float PoiseDecayAfter = 2f;
        public float StaggerSeconds = 3f;
        public float StaggerBonus = 1.5f;

        /// <summary>Trùm còn ≤ PhaseTwoBelow máu: gầm lên (không bị đánh BossRoarSeconds giây), mở chiêu riêng, gọi quái ngay.</summary>
        public float PhaseTwoBelow = 0.66f;
        public float BossRoarSeconds = 1.1f;

        /// <summary>Quái đầu đàn (màn 4): máu / công / thân to hơn quái thường bấy nhiêu lần.</summary>
        public float EliteHp = 2.6f;
        public float EliteAtk = 1.25f;
        public float EliteSize = 1.3f;

        /// <summary>Màn hái quả sáng: cùng lúc có tối đa PickupsAtOnce quả, quả mới hiện sau PickupEvery giây; chạm cách ≤ PickupReach thì hái,
        /// mỗi quả hồi PickupHeal máu. Quái còn ≤ CollectRefill con thì đợt mới kéo tới (quái kéo tới mãi cho tới khi hái đủ).</summary>
        public int PickupsAtOnce = 1;
        public float PickupEvery = 1.2f;
        public float PickupReach = 0.75f;
        public float PickupHeal = 0.05f;
        public int CollectRefill = 1;

        /// <summary>Màn giữ tổ: tổ chim ở giữa bãi, máu = máu quái chuẩn × WardHp, thủ = thủ quái chuẩn × WardDef. Quái "cướp tổ" nhắm vào tổ.</summary>
        public float WardHp = 3.2f;
        public float WardDef = 0.6f;
        public float WardSize = 0.5f;

        /// <summary>G70 "Vẽ đường săn": khác null = săn kiểu vẽ đường (bản thử); null = kiểu cũ (kéo chạy).</summary>
        public HuntPathConfig Path;
    }

    /// <summary>1 con quái xuất hiện: loại, phía nào của bãi (+1 bên phải, -1 bên trái), chờ bao giây sau con trước.</summary>
    public struct HuntSpawn
    {
        public MonsterKind Kind;
        public int Side;
        public float Delay;

        /// <summary>Quái đầu đàn (to, trâu, có thế đứng như trùm) / quái cướp tổ (nhắm vào tổ chim thay vì bé).</summary>
        public bool Elite, Raider;

        /// <summary>G70 (vẽ đường): đứng đúng chỗ trong đội hình — góc trên vành bãi (rad) + lùi ra ngoài mép thêm bao nhiêu mét.</summary>
        public bool Placed;
        public float Angle, Back;

        /// <summary>G70: con thêm cho đông, không tính sổ tay / hạt giống / nhiệm vụ.</summary>
        public bool Extra;

        /// <summary>G71: ấn trên đầu (từ lớp ngoài vào), phải vẽ đúng hình mới vỡ. null = không mang ấn.</summary>
        public Shape[] Seals;
    }

    /// <summary>
    /// Mục tiêu của màn (Phase 24) — mỗi chương 6 màn, mỗi màn chơi 1 kiểu cho đỡ nhàm:
    /// hạ hết quái / hái đủ quả sáng giữa lúc quái kéo tới / hạ con đầu đàn / giữ tổ chim không bị phá / đánh trùm.
    /// </summary>
    public enum HuntGoal { Clear = 0, Collect = 1, Elite = 2, Protect = 3, Boss = 4 }

    public sealed class HuntWave
    {
        public readonly List<HuntSpawn> Spawns = new List<HuntSpawn>();
    }

    /// <summary>
    /// Kịch bản 1 màn Săn quái: các đợt quái + chỉ số chuẩn của vùng + mục tiêu màn. Cố định theo màn (cùng màn = cùng đợt quái).
    /// Phase 24 (chương 6 màn): màn 1–2 hạ hết quái, màn 3 hái quả sáng, màn 4 có quái đầu đàn, màn 5 giữ tổ chim, màn 6 đánh trùm.
    /// </summary>
    public sealed class HuntPlan
    {
        /// <summary>G71: quái cắn mạnh gấp mấy ở kiểu vẽ đường (chỉnh riêng từng màn).</summary>
        public float PathAtk = 1f;

        private static readonly MonsterKind[][] Pools =
        {
            new[] { MonsterKind.Slime, MonsterKind.Bat },                                                // Đồi Cỏ Gió
            new[] { MonsterKind.Mushroom, MonsterKind.Slime, MonsterKind.Bat },                          // Rừng Nấm
            new[] { MonsterKind.Golem, MonsterKind.Slime, MonsterKind.Bat, MonsterKind.Mushroom },       // Hồ Sương
            new[] { MonsterKind.Boar, MonsterKind.Bat, MonsterKind.Golem, MonsterKind.Slime },           // Núi Lửa (chương sau)
            new[] { MonsterKind.Golem, MonsterKind.Bat, MonsterKind.Boar, MonsterKind.Mushroom },        // Hang Pha Lê (chương sau)
        };

        private static readonly MonsterKind[] Bosses =
            { MonsterKind.KingSlime, MonsterKind.MushroomKing, MonsterKind.StoneGolem, MonsterKind.BoarChief, MonsterKind.CrystalGolem };

        /// <summary>Vùng đầu tiên có loài quái này (sổ tay quái rừng chỉ chỗ gặp, Phase 10.3). -1 = không vùng nào.</summary>
        public static int FirstRegionOf(MonsterKind kind)
        {
            for (int r = 0; r < Pools.Length; r++)
            {
                if (Bosses[r] == kind) return r;
                foreach (MonsterKind k in Pools[r])
                    if (k == kind) return r;
            }
            return -1;
        }

        /// <summary>Tên 5 màn thường của mỗi vùng (màn 6 = tên trùm).</summary>
        private static readonly string[][] Titles =
        {
            new[] { "Chất nhờn đầu đồi", "Dơi gió", "Quả sáng trên đồi", "Đầu đàn chất nhờn", "Giữ tổ chim sẻ" },
            new[] { "Nấm độc ven rừng", "Dơi hang nấm", "Quả sáng giữa rừng", "Đầu đàn rừng nấm", "Giữ tổ chim gõ kiến" },
            new[] { "Đá rêu bờ hồ", "Dơi mặt hồ", "Quả sáng trong sương", "Đầu đàn hồ sương", "Giữ tổ vịt trời" },
            new[] { "Heo rừng nham thạch", "Dơi lửa", "Quả sáng núi lửa", "Đầu đàn núi lửa", "Giữ tổ chim lửa" },
            new[] { "Đá pha lê", "Dơi pha lê", "Quả sáng trong hang", "Đầu đàn hang sâu", "Giữ tổ chim hang" },
        };

        public int Region;
        public int Number;
        public bool Boss;
        public string Title;
        public MonsterKind BossKind;
        public readonly List<HuntWave> Waves = new List<HuntWave>();

        /// <summary>Mục tiêu màn; Collect: số quả sáng phải hái.</summary>
        public HuntGoal Goal;
        public int GoalCount;

        /// <summary>Chỉ số chuẩn của quái (thú chuẩn của giai đoạn vùng × hệ số màn).</summary>
        public float RefHp, RefAtk, RefDef, RefSpd;

        public int TotalMonsters
        {
            get
            {
                int n = 0;
                foreach (HuntWave w in Waves) n += w.Spawns.Count;
                return n;
            }
        }

        /// <summary>Loại quái có trong màn (để bản đồ / thẻ màn ghi "Gặp: ...").</summary>
        public List<MonsterKind> Kinds
        {
            get
            {
                var k = new List<MonsterKind>();
                foreach (HuntWave w in Waves)
                    foreach (HuntSpawn s in w.Spawns)
                        if (!k.Contains(s.Kind)) k.Add(s.Kind);
                return k;
            }
        }

        /// <summary>Mục tiêu theo số màn trong chương (1..6): màn trùm luôn là Boss.</summary>
        public static HuntGoal GoalFor(int number, bool boss) =>
            boss ? HuntGoal.Boss : number == 3 ? HuntGoal.Collect : number == 4 ? HuntGoal.Elite : number == 5 ? HuntGoal.Protect : HuntGoal.Clear;

        /// <summary>Câu mục tiêu ngắn cho thẻ màn / HUD.</summary>
        public string GoalText
        {
            get
            {
                switch (Goal)
                {
                    case HuntGoal.Collect: return "Hái đủ " + GoalCount + " quả sáng";
                    case HuntGoal.Elite: return "Hạ con đầu đàn";
                    case HuntGoal.Protect: return "Giữ tổ chim, đừng để quái phá";
                    case HuntGoal.Boss: return "Hạ trùm " + MonsterBook.Get(BossKind).Name;
                    default: return "Hạ hết quái";
                }
            }
        }

        public static string TitleFor(int region, int number, bool boss) =>
            boss ? MonsterBook.Get(Bosses[Math.Max(0, Math.Min(Bosses.Length - 1, region))]).Name
                 : Titles[Math.Max(0, Math.Min(Titles.Length - 1, region))][Math.Max(0, Math.Min(4, number - 1))];

        /// <summary>Dựng kịch bản cho 1 màn (region 0..4, number 1..6, boss = màn trùm) với chỉ số chuẩn cho trước.</summary>
        public static HuntPlan Create(int region, int number, bool boss, PetStats reference)
        {
            int r = Math.Max(0, Math.Min(Pools.Length - 1, region));
            MonsterKind[] pool = Pools[r];
            var rng = new SeededRandom(0x4A57_0000UL + (ulong)(r * 16 + number), 3UL);
            var plan = new HuntPlan
            {
                Region = r, Number = number, Boss = boss, Title = TitleFor(r, number, boss), BossKind = Bosses[r], Goal = GoalFor(number, boss),
                RefHp = reference.Hp, RefAtk = reference.Atk, RefDef = reference.Def, RefSpd = reference.Spd,
            };
            switch (plan.Goal)
            {
                case HuntGoal.Boss:
                {
                    var adds = new HuntWave();
                    for (int i = 0; i < 4; i++)
                        adds.Spawns.Add(new HuntSpawn { Kind = pool[i % pool.Length], Side = i % 2 == 0 ? 1 : -1, Delay = i == 0 ? 0f : 0.9f });
                    plan.Waves.Add(adds);
                    var bossWave = new HuntWave();
                    bossWave.Spawns.Add(new HuntSpawn { Kind = Bosses[r], Side = 1, Delay = 0f });
                    bossWave.Spawns.Add(new HuntSpawn { Kind = pool[0], Side = -1, Delay = 1.5f });
                    bossWave.Spawns.Add(new HuntSpawn { Kind = pool[1 % pool.Length], Side = -1, Delay = 1.2f });
                    plan.Waves.Add(bossWave);
                    break;
                }
                case HuntGoal.Collect:   // quái kéo tới từng tốp nhỏ, lặp lại tới khi hái đủ quả
                    plan.GoalCount = 5 + r;
                    for (int w = 0; w < 3; w++)
                    {
                        var wave = new HuntWave();
                        for (int i = 0; i < 3; i++)
                            wave.Spawns.Add(new HuntSpawn { Kind = pool[(i + w) % pool.Length], Side = (i + w) % 2 == 0 ? 1 : -1, Delay = i == 0 ? 0f : 1f + (float)rng.NextDouble() * 0.6f });
                        plan.Waves.Add(wave);
                    }
                    break;
                default:
                    for (int w = 0; w < 3; w++)
                    {
                        var wave = new HuntWave();
                        int count = 3 + Math.Min(4, number) / 2 + w;
                        bool elite = plan.Goal == HuntGoal.Elite && w == 2;
                        if (elite) wave.Spawns.Add(new HuntSpawn { Kind = pool[0], Side = 1, Delay = 0f, Elite = true });   // đầu đàn ra trước, bầy theo sau
                        for (int i = 0; i < (elite ? count - 2 : count); i++)
                        {
                            // đợt đầu: quái đặc trưng của vùng (dạy cách đánh), đợt sau trộn dần cả bầy
                            MonsterKind kind = w == 0 ? pool[i % Math.Min(pool.Length, number >= 2 ? 2 : 1)]
                                                      : pool[(i + w + number) % pool.Length];
                            int side = w == 0 ? 1 : w == 1 ? (i % 2 == 0 ? 1 : -1) : (rng.NextDouble() < 0.5 ? 1 : -1);
                            bool raider = plan.Goal == HuntGoal.Protect && i % 2 == 1;
                            float delay = i == 0 && !elite ? 0f : 0.7f + (float)rng.NextDouble() * 0.7f;
                            wave.Spawns.Add(new HuntSpawn { Kind = kind, Side = side, Delay = delay, Raider = raider });
                        }
                        plan.Waves.Add(wave);
                    }
                    break;
            }
            return plan;
        }
    }

    /// <summary>Chỉ số của bé khi đi săn (lấy từ chỉ số trận, đã tính bệnh).</summary>
    public struct HunterStats
    {
        public float Hp, Atk, Def, Spd, Crit;

        public static HunterStats From(PetStats s) => new HunterStats { Hp = s.Hp, Atk = s.Atk, Def = s.Def, Spd = s.Spd, Crit = s.Crit };
    }
}
