using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Tập tính vườn theo loài (Phase 20.5). Số = thứ tự khai báo: thêm mới thì thêm ở cuối.</summary>
    public enum HabitKind
    {
        None = 0,
        ChaseButterfly = 1,   // mèo: nhảy tung tăng đuổi bướm, rình rồi vồ
        Prowl = 2,            // hổ: rình bò sát đất quanh vườn rồi vồ chiếc lá
        ClawTree = 3,         // mèo / hổ / gấu: chồm lên thân cây mài vuốt
        CircleTree = 4,       // chim: bay vòng quanh tán cây
        PerchTree = 5,        // chim: bay lên đậu cành cây hót
        Sunbathe = 6,         // rắn / rùa: ra chỗ nắng duỗi mình phơi nắng
        CoilShade = 7,        // rắn: cuộn tròn nằm nghỉ dưới bóng cây
        SkyLoop = 8,          // rồng / đại bàng: bay một vòng thật cao trên vườn
        Explore = 9,          // đi đánh hơi khám phá vài chỗ
        SkillShow = 10,       // khoe kỹ năng của dạng Loài × Hệ (phun lửa lên trời, hóa đá chiếc lá...)
        Zoomies = 11,         // mèo / chó / cáo vui quá: phi vòng vòng khắp vườn rồi phanh gấp
        RollGrass = 12,       // lăn lộn trên cỏ, cỏ vụn bay
        ChaseTail = 13,       // xoay vòng đuổi theo đuôi mình rồi chóng mặt
        PounceLeaf = 14,      // mèo: lá rơi, rình lắc mông rồi vồ, vờn lá bằng chân
        BellyUp = 15,         // mèo / chó / cáo: nằm lăn ngửa phơi bụng, 4 chân co lên, ngoái nhìn người chơi đòi gãi bụng
        PawWater = 16,        // mèo / chó / cáo / hổ / gấu: ra bờ suối hoặc bờ ao sen, thò chân khều vọc nước, nước bắn tung tóe (Dat 16/12)
        HideBush = 17,        // mèo / chó / cáo / hổ: rón rén chui vào bụi cây trốn, bụi khẽ rung; bạn chạm bụi là bé nhảy ra (Dat 16/12)
        WaterCrops = 18,      // việc vườn: ngậm lá sen ra ao múc nước, chạy về nghiêng lá tưới luống rau (Dat 16/12)
        CatchBug = 19,        // việc vườn: rình rồi vồ con sâu đang gặm rau
        Toilet = 20,          // đi vệ sinh: ra góc cát (hoặc bãi cỏ khi chưa quen), cào cát lấp
        Drink = 21,           // khát nước (Dat 16/12): ra bờ hồ / bờ suối khom người liếm nước chụt chụt, xong liếm mép
        BushDry = 22,         // tắm xong (Dat 17/12): lắc mình rồi chui vào 1 bụi cây sạch cọ người cho khô, chui ra lông xù bông (bộ não thỉnh thoảng chọn)
        // ---- 18/12: phản ứng khi bạn đốt đồ chơi 1 lần ở quầy (pháo hoa / đèn trời); không tự chọn, chỉ quầy hàng gọi ----
        ShowWatch = 23,       // ngồi ngẩng nhìn pháo hoa / đèn trời, mỗi tiếng nổ lại nhún nhảy reo
        ShowPeekTree = 24,    // hơi sợ: chạy ra núp sau gốc cây, ló đầu ra nhìn, nổ to thì rụt lại
        ShowHideBush = 25,    // sợ: lao vào bụi cây gần nhất nằm im, bụi run theo từng tiếng nổ
        ShowHideCorner = 26,  // sợ lắm: chạy vào góc ổ ngủ / góc vườn co rúm, tai cụp, chờ hết nổ mới dám ra
        SowSeeds = 28,        // bạn chọn hạt cho luống trống (Dat 28/12): bé ra đào 3 hố nhỏ, thả hạt, lấp lại; chỉ làm khi được nhờ
        HarvestCrops = 29,    // luống chín, bạn chạm: bé hái quả chất lên lá sen, tha ra giỏ; chỉ làm khi được nhờ
        SandPlay = 27,        // bạn chạm góc cát (Dat 24/12): bé chạy ra cào cát, rồi lấp lại, 2 chỗ liền; không tự chọn
        Company = 30,         // vườn có khách (G116): bé chơi với bé khác, buổi chơi chung dẫn bé; không tự chọn
    }

    /// <summary>Việc bé vừa tự làm trong vườn (16/12) — bộ não ghi nhớ thành nếp (giờ nào hay làm việc gì) + nhật ký.</summary>
    public enum DeedKind
    {
        HideBush = 0,       // chui bụi trốn
        FoundInBush = 1,    // trốn trong bụi bị bạn tìm thấy (trò trốn tìm với bạn)
        WaterCrops = 2,     // ngậm lá sen ra ao múc nước tưới luống rau
        CatchBug = 3,       // bắt sâu trên luống rau
        ToiletGrass = 4,    // đi vệ sinh bậy trên cỏ
        ToiletSand = 5,     // tự ra góc cát đi vệ sinh, cào cát lấp
    }

    /// <summary>Bé vừa tự làm 1 việc (EventBus): InstinctService ghi vào bộ não.</summary>
    public readonly struct PetDeed
    {
        public readonly DeedKind Kind;

        public PetDeed(DeedKind kind) => Kind = kind;
    }

    /// <summary>Kế hoạch 1 tập tính: loại, bao lâu, câu bé nói; khoe kỹ năng thì kèm chiêu (tên, kiểu hình, dáng tung chiêu, hệ).</summary>
    public sealed class HabitPlan
    {
        public HabitKind Kind;
        public float Seconds;

        /// <summary>Bé kêu gì lúc bắt đầu (Phase 27 mốc 4: không còn câu viết sẵn, chỉ tiếng kêu theo cảm xúc).</summary>
        public VoiceMood Voice;

        /// <summary>Việc vườn rau bạn nhờ mà tập tính này đang làm (28/12). null = bé tự ý làm.</summary>
        public FarmOrder Order;

        public string SkillName;
        public SkillLook Look;
        public AttackMotion Motion;
        public BattleElement Element;
        public float Windup = 0.6f;
        public int Hits = 1;

        /// <summary>Khoe lên trời (phun, gầm, hào quang...) — false = nhắm vào mục tiêu trước mặt (chiếc lá, viên sỏi) như cào / vồ / cắn.</summary>
        public bool Upward;

        /// <summary>Choáng kiểu gì nếu chiêu có choáng (hóa đá chiếc lá, đóng băng giọt sương...).</summary>
        public StunLook StunAs;
        public bool Stuns;

        /// <summary>Làm với hình nộm ở sân sau: cào vào hình nộm thay gốc cây, chiêu nhắm vào hình nộm thay chiếc lá.</summary>
        public bool Dummy;
    }

    public sealed class HabitConfig
    {
        /// <summary>Mở vườn: chờ bấy nhiêu giây mới bắt đầu làm tập tính (cho bạn chào bé trước).</summary>
        public float FirstDelaySeconds = 18f;

        /// <summary>Giãn cách giữa 2 tập tính / giữa 2 lần khoe kỹ năng.</summary>
        public float HabitGapSeconds = 30f, SkillGapSeconds = 120f;

        /// <summary>Mỗi lần bé rảnh tự quyết việc: tỉ lệ làm tập tính (nhân theo tính nết), trong đó tỉ lệ khoe kỹ năng.</summary>
        public float BaseChance = 0.5f, SkillChance = 0.3f;

        /// <summary>Đủ sức mới làm (năng lượng / no bụng 0..100).</summary>
        public float MinEnergy = 35f, MinSatiety = 25f;

        /// <summary>Phase 24: trò tự chơi (phi vòng vòng, lăn cỏ, đuổi đuôi, vồ lá) chỉ khi bé vui + còn sức — bé buồn / mệt thì không nghịch.</summary>
        public float PlayMinMood = 50f, PlayMinEnergy = 45f;
    }

    /// <summary>
    /// Tập tính vườn theo loài + bé tự khoe kỹ năng (Phase 20.5, C# thuần): khi bé rảnh và bộ não của bé tự chọn việc, thỉnh thoảng bé làm
    /// đúng tập tính của loài mình (mèo đuổi bướm, hổ rình mồi, chim bay quanh cây, rắn phơi nắng, rồng bay lượn trên vườn...) hoặc khoe
    /// 1 kỹ năng đã mở của dạng Loài × Hệ (Mèo Hỏa Ngục cào lửa, Rắn Thạch Nhãn nhìn hóa đá chiếc lá, Rồng Hỏa Diệm phun lửa lên trời).
    /// Chọn gì theo tính nết bộ não đã học (ham chơi, tò mò, gan dạ, hiếu thắng, lười...), giờ trong ngày (phơi nắng ban ngày, bướm ban ngày),
    /// trời mưa (ít bay, không phơi nắng), sức khỏe (mệt / ốm / đói / buồn ngủ thì thôi). Có giãn cách để bé không làm liên tục.
    /// View (GardenHabits) dựng mục tiêu (bướm, cây, chỗ nắng, bầu trời) + điều khiển thân + hiệu ứng.
    /// </summary>
    public sealed class HabitService
    {
        private readonly PetService _pets;
        private readonly HabitConfig _cfg;
        private float _clock, _nextHabit, _nextSkill;
        private HabitKind _last;

        public HabitService(PetService pets, HabitConfig cfg = null)
        {
            _pets = pets;
            _cfg = cfg ?? new HabitConfig();
            _nextHabit = _cfg.FirstDelaySeconds;
            _nextSkill = _cfg.FirstDelaySeconds + 30f;
        }

        public HabitConfig Config => _cfg;

        /// <summary>Bộ chiêu hiện tại của bé (giai đoạn + hệ + loài) — App nối BattleSession.KitOf(evo).</summary>
        public Func<BattleKit> Kit { get; set; }

        /// <summary>Giờ địa phương 0..24 (phơi nắng ban ngày, bướm ban ngày).</summary>
        public Func<float> Hour { get; set; }

        public Func<bool> Rainy { get; set; }

        /// <summary>
        /// 16/12: bộ não đã quen làm tập tính này vào giờ này chưa (0..1, InstinctService.HabitPull) — quen rồi thì hay làm hơn
        /// (vd bé hay trốn bụi buổi chiều, tối nào cũng tưới rau). null = không tính.
        /// </summary>
        public Func<HabitKind, float> Learned { get; set; }

        /// <summary>
        /// 16/12: việc cần làm ngay (tưới luống khô, bắt sâu, đi vệ sinh) — trả về tập tính phải làm hoặc None. Việc gấp đi trước tập tính chơi,
        /// không cần lượt ngẫu nhiên (bé buồn vệ sinh thì đi luôn). App nối GardenChores.
        /// </summary>
        public Func<HabitKind> Chore { get; set; }

        /// <summary>Việc vườn + vệ sinh (16/12). Có thì Pick hỏi nó khi Chore chưa gắn, Tick chạy nó theo.</summary>
        public GardenChores Chores { get; set; }

        /// <summary>Tập tính vừa làm (bảng DEV).</summary>
        public HabitKind Last => _last;

        public void Tick(float dt)
        {
            _clock += Math.Max(0f, dt);
            Chores?.Tick(dt);
        }

        /// <summary>DEV: cho làm tập tính / khoe kỹ năng ngay lần quyết việc tới.</summary>
        public void ClearCooldowns()
        {
            _nextHabit = 0f;
            _nextSkill = 0f;
        }

        /// <summary>
        /// Bé rảnh, đang tự quyết việc: có làm tập tính không, làm gì. roll* = số ngẫu nhiên 0..1 (cùng số → cùng kết quả). null = không.
        /// </summary>
        public HabitPlan Pick(double roll, double roll2, double roll3)
        {
            if (_pets == null || !_pets.HasPet) return null;
            PetData pet = _pets.Current;
            if (pet.IsSleeping) return null;
            HabitKind chore = Chore != null ? Chore() : Chores?.Next() ?? HabitKind.None;   // việc gấp (vệ sinh) / việc vườn: không chờ giãn cách tập tính
            if (chore != HabitKind.None)
            {
                _nextHabit = _clock + _cfg.HabitGapSeconds;
                _last = chore;
                return new HabitPlan { Kind = chore, Seconds = SecondsOf(chore), Voice = VoiceOf(chore) };
            }
            if (_clock < _nextHabit || HealthRules.IsIll(pet.Health.Stage) || pet.Health.Stage == HealthStage.Tired) return null;
            if (pet.Needs.Energy < _cfg.MinEnergy || pet.Needs.Satiety < _cfg.MinSatiety) return null;
            BrainData b = pet.Brain;
            float T(TraitKind k) => BrainRules.Trait(b, k);
            float chance = _cfg.BaseChance * (0.55f + 0.5f * T(TraitKind.Playful) + 0.35f * T(TraitKind.Curious) - 0.35f * T(TraitKind.Lazy));
            if (roll >= chance) return null;

            float hour = Hour?.Invoke() ?? 12f;
            bool rainy = Rainy?.Invoke() ?? false;
            HabitPlan plan = null;
            BattleKit kit = Kit?.Invoke() ?? BattleKit.For(0, 0);
            float skillChance = _cfg.SkillChance * (0.45f + 0.6f * T(TraitKind.Competitive) + 0.4f * T(TraitKind.Brave) + 0.25f * T(TraitKind.Playful));
            if (_clock >= _nextSkill && roll2 < skillChance) plan = SkillShow(kit, roll3);
            if (plan == null)
            {
                Species s = SpeciesCatalog.Of(pet.Dna).Id;
                bool playful = pet.Needs.Mood >= _cfg.PlayMinMood && pet.Needs.Energy >= _cfg.PlayMinEnergy;
                HabitKind k = Choose(playful ? HabitsOf(s) : WithoutPlay(HabitsOf(s)), b, hour, rainy, _last, roll3, Learned);
                if (k == HabitKind.None) return null;
                plan = new HabitPlan { Kind = k, Seconds = SecondsOf(k), Voice = VoiceOf(k) };
            }
            else _nextSkill = _clock + _cfg.SkillGapSeconds;
            _nextHabit = _clock + _cfg.HabitGapSeconds;
            _last = plan.Kind;
            return plan;
        }

        /// <summary>Tập tính của từng loài (5 loài đã làm đẹp có tập tính riêng rõ nét; 7 loài tạm dùng tập tính gần nhất).</summary>
        public static HabitKind[] HabitsOf(Species s)
        {
            switch (s)
            {
                case Species.Cat: return new[] { HabitKind.ChaseButterfly, HabitKind.ClawTree, HabitKind.Explore, HabitKind.Zoomies, HabitKind.RollGrass, HabitKind.ChaseTail, HabitKind.PounceLeaf, HabitKind.BellyUp, HabitKind.PawWater, HabitKind.HideBush };
                case Species.Tiger: return new[] { HabitKind.Prowl, HabitKind.ClawTree, HabitKind.Explore, HabitKind.PawWater, HabitKind.HideBush };
                case Species.Sparrow: return new[] { HabitKind.CircleTree, HabitKind.PerchTree };
                case Species.Snake: return new[] { HabitKind.Sunbathe, HabitKind.CoilShade };
                case Species.Dragon: return new[] { HabitKind.SkyLoop, HabitKind.Sunbathe, HabitKind.Explore };
                case Species.Eagle: return new[] { HabitKind.SkyLoop, HabitKind.PerchTree, HabitKind.CircleTree };
                case Species.Bear: return new[] { HabitKind.ClawTree, HabitKind.Explore, HabitKind.PawWater };
                case Species.Turtle: return new[] { HabitKind.Sunbathe };
                case Species.Dog:
                case Species.Fox: return new[] { HabitKind.Explore, HabitKind.ChaseButterfly, HabitKind.Zoomies, HabitKind.RollGrass, HabitKind.ChaseTail, HabitKind.BellyUp, HabitKind.PawWater, HabitKind.HideBush };
                default: return new[] { HabitKind.Explore };
            }
        }

        /// <summary>Trò tự chơi cho vui (cần bé vui + còn sức).</summary>
        public static bool IsPlay(HabitKind k) =>
            k == HabitKind.Zoomies || k == HabitKind.RollGrass || k == HabitKind.ChaseTail || k == HabitKind.PounceLeaf || k == HabitKind.PawWater ||
            k == HabitKind.HideBush;

        /// <summary>Bỏ các trò tự chơi khỏi danh sách (bé đang buồn / mệt).</summary>
        public static HabitKind[] WithoutPlay(HabitKind[] habits)
        {
            var list = new List<HabitKind>(habits.Length);
            foreach (HabitKind k in habits)
                if (!IsPlay(k)) list.Add(k);
            return list.ToArray();
        }

        /// <summary>Hệ số hợp tính nết + giờ + trời cho 1 tập tính (0 = không làm được lúc này).</summary>
        public static float Weight(HabitKind k, BrainData b, float hour, bool rainy)
        {
            float T(TraitKind t) => BrainRules.Trait(b, t);
            bool day = hour >= 7f && hour < 18f;
            switch (k)
            {
                case HabitKind.ChaseButterfly: return day && !rainy ? 0.6f + T(TraitKind.Playful) - 0.3f * T(TraitKind.Lazy) : 0f;
                case HabitKind.Prowl: return 0.5f + 0.7f * T(TraitKind.Brave) + 0.4f * T(TraitKind.Curious);
                case HabitKind.ClawTree: return 0.45f + 0.6f * T(TraitKind.Competitive) + 0.3f * T(TraitKind.Playful);
                case HabitKind.CircleTree: return rainy ? 0.1f : 0.6f + 0.6f * T(TraitKind.Playful) + 0.4f * T(TraitKind.Curious);
                case HabitKind.PerchTree: return 0.5f + 0.6f * T(TraitKind.Lazy) + 0.3f * T(TraitKind.Curious);
                case HabitKind.Sunbathe: return day && !rainy && hour >= 8f && hour < 16.5f ? 0.6f + 0.9f * T(TraitKind.Lazy) : 0f;
                case HabitKind.CoilShade: return 0.45f + 0.7f * T(TraitKind.Lazy) + 0.2f * T(TraitKind.Clingy);
                case HabitKind.SkyLoop: return rainy ? 0.15f : 0.6f + 0.6f * T(TraitKind.Brave) + 0.4f * T(TraitKind.Playful);
                case HabitKind.Explore: return 0.4f + 0.8f * T(TraitKind.Curious);
                case HabitKind.Zoomies: return 0.25f + 0.8f * T(TraitKind.Playful) - 0.4f * T(TraitKind.Lazy);
                case HabitKind.RollGrass: return rainy ? 0.05f : 0.3f + 0.5f * T(TraitKind.Playful) + 0.3f * T(TraitKind.Lazy);
                case HabitKind.ChaseTail: return 0.25f + 0.7f * T(TraitKind.Playful);
                case HabitKind.PounceLeaf: return 0.35f + 0.6f * T(TraitKind.Playful) + 0.3f * T(TraitKind.Curious);
                case HabitKind.BellyUp: return rainy ? 0.05f : 0.3f + 0.5f * T(TraitKind.Lazy) + 0.5f * T(TraitKind.Clingy);
                case HabitKind.PawWater: return rainy ? 0.05f : 0.3f + 0.5f * T(TraitKind.Playful) + 0.4f * T(TraitKind.Curious) - 0.2f * T(TraitKind.Lazy);
                // bé ham chơi / tò mò hay trốn tìm; bé gan dạ ít trốn hơn; mưa thì chui bụi trú
                case HabitKind.HideBush: return 0.25f + 0.5f * T(TraitKind.Playful) + 0.3f * T(TraitKind.Curious) - 0.2f * T(TraitKind.Brave) + (rainy ? 0.3f : 0f);
                default: return 0f;
            }
        }

        /// <summary>Chọn 1 tập tính theo trọng số (vừa làm thì giảm cho đỡ lặp).</summary>
        public static HabitKind Choose(HabitKind[] habits, BrainData b, float hour, bool rainy, HabitKind last, double roll, Func<HabitKind, float> learned = null)
        {
            if (habits == null || habits.Length == 0) return HabitKind.None;
            float total = 0f;
            var w = new float[habits.Length];
            for (int i = 0; i < habits.Length; i++)
            {
                w[i] = Weight(habits[i], b, hour, rainy) * (habits[i] == last ? 0.35f : 1f);
                if (learned != null) w[i] *= 1f + 2f * Math.Max(0f, Math.Min(1f, learned(habits[i])));   // nếp quen: đúng giờ hay làm thì càng hay làm
                total += w[i];
            }
            if (total <= 1e-5f) return HabitKind.None;
            double pick = roll * total;
            for (int i = 0; i < habits.Length; i++)
            {
                pick -= w[i];
                if (pick < 0.0) return habits[i];
            }
            return habits[habits.Length - 1];
        }

        /// <summary>
        /// Khoe 1 kỹ năng đã mở của bộ chiêu (chiêu hệ 1..3, Tuyệt chiêu): chiêu càng mạnh càng ít khoe. Chưa có hệ / chưa mở chiêu = null.
        /// </summary>
        public static HabitPlan SkillShow(BattleKit kit, double roll)
        {
            var open = new List<SkillSpec>(4);
            var weights = new List<float>(4);
            for (int slot = 0; slot < 4; slot++)
            {
                SkillSpec s = FormSkills.SlotSpec(kit, slot);
                if (s == null) continue;
                open.Add(s);
                weights.Add(slot == 3 ? 0.5f : 1f);
            }
            if (open.Count == 0) return null;
            float total = 0f;
            foreach (float x in weights) total += x;
            double pick = roll * total;
            int idx = open.Count - 1;
            for (int i = 0; i < open.Count; i++)
            {
                pick -= weights[i];
                if (pick < 0.0)
                {
                    idx = i;
                    break;
                }
            }
            SkillSpec spec = open[idx];
            SpeciesDef def = kit.SpeciesDef;
            AttackMotion motion = spec.Motion ?? (def != null ? def.Cast : AttackMotion.Breath);
            return new HabitPlan
            {
                Kind = HabitKind.SkillShow, Seconds = 4.5f + spec.Windup + Math.Max(0, spec.Hits - 1) * spec.HitGap, SkillName = spec.Name, Look = spec.Look ?? SkillLook.Spin,
                Motion = motion, Element = kit.Element, Windup = Math.Max(0.35f, spec.Windup) * 1.25f, Hits = Math.Max(1, spec.Hits), Upward = !Melee(spec.Look ?? SkillLook.Spin),
                Stuns = spec.StunSeconds > 0f, StunAs = spec.StunAs, Voice = VoiceMood.Happy,
            };
        }

        /// <summary>
        /// Bé chơi với hình nộm (Dat 26/12: "bé ra đó thể hiện skill hoặc cào móng"): Baby / Child / Teen chưa có hệ thì cào móng;
        /// Adult / Ultimate thì phần nhiều khoe 1 chiêu của mình vào hình nộm, thỉnh thoảng vẫn cào.
        /// </summary>
        public static HabitPlan DummyPlay(BattleKit kit, double rollShow, double rollSkill)
        {
            HabitPlan show = kit.Element != BattleElement.None && rollShow < DummyShowChance ? SkillShow(kit, rollSkill) : null;
            if (show != null)
            {
                show.Dummy = true;
                show.Upward = false;
                show.Seconds += 3f;   // đi ra chỗ đứng khoe
                return show;
            }
            return new HabitPlan { Kind = HabitKind.ClawTree, Seconds = SecondsOf(HabitKind.ClawTree), Voice = VoiceOf(HabitKind.ClawTree), Dummy = true };
        }

        public const double DummyShowChance = 0.65;

        /// <summary>Kiểu chiêu đánh gần (nhắm vào mục tiêu trước mặt) hay chiêu tung lên / ra xa.</summary>
        public static bool Melee(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.Bite:
                case SkillLook.Headbutt:
                case SkillLook.Claw:
                case SkillLook.ClawSlash:
                case SkillLook.PounceImpact:
                case SkillLook.VenomFang:
                case SkillLook.Constrict:
                case SkillLook.TailSweep:
                case SkillLook.Spin:
                case SkillLook.Dive:
                case SkillLook.DiveStrike:
                case SkillLook.Hammer:
                case SkillLook.Spikes:
                case SkillLook.Clones:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Phản ứng với pháo hoa / đèn trời kéo dài tối đa bao lâu (màn bắn dài nhất ~16 s + lúc ra / vào chỗ núp).</summary>
        public const float ShowSeconds = 24f;

        /// <summary>Tập tính chỉ quầy hàng gọi (pháo hoa / đèn trời), bộ não không tự chọn.</summary>
        public static bool IsShowReaction(HabitKind k) => k >= HabitKind.ShowWatch && k <= HabitKind.ShowHideCorner;

        /// <summary>Tập tính ứng với việc vườn rau bạn nhờ.</summary>
        public static HabitKind KindOf(FarmJob job) =>
            job == FarmJob.Sow ? HabitKind.SowSeeds : job == FarmJob.Bug ? HabitKind.CatchBug : job == FarmJob.Water ? HabitKind.WaterCrops : HabitKind.HarvestCrops;

        /// <summary>
        /// Bạn nhờ việc vườn thì bé bỏ dở tập tính này ra làm ngay không: đang chơi, nằm phơi nắng... thì bỏ; đang làm việc vườn, đi vệ sinh, uống nước,
        /// xem / sợ pháo hoa thì để bé xong đã.
        /// </summary>
        public static bool YieldsToOrder(HabitKind k) =>
            !IsShowReaction(k) && k != HabitKind.WaterCrops && k != HabitKind.CatchBug && k != HabitKind.SowSeeds && k != HabitKind.HarvestCrops &&
            k != HabitKind.Toilet && k != HabitKind.Drink && k != HabitKind.BushDry;

        public static float SecondsOf(HabitKind k)
        {
            switch (k)
            {
                case HabitKind.ChaseButterfly: return 13f;
                case HabitKind.Prowl: return 11f;
                case HabitKind.ClawTree: return 9f;
                case HabitKind.CircleTree: return 12f;
                case HabitKind.PerchTree: return 11f;
                case HabitKind.Sunbathe: return 16f;
                case HabitKind.CoilShade: return 14f;
                case HabitKind.SkyLoop: return 12f;
                case HabitKind.Zoomies: return 9f;
                case HabitKind.RollGrass: return 13f;   // đi tới bãi cỏ (tối đa 5 giây) + cả lượt lăn 5,4 giây + đứng dậy
                case HabitKind.ChaseTail: return TailChase.Seconds + 3f;   // dư ra để đứng dậy đã nếu đang nằm
                case HabitKind.PounceLeaf: return 13f;
                case HabitKind.BellyUp: return 13f;
                case HabitKind.PawWater: return 15f;
                case HabitKind.HideBush: return 24f;
                case HabitKind.WaterCrops: return 40f;
                case HabitKind.SowSeeds: return 40f;
                case HabitKind.HarvestCrops: return 45f;
                case HabitKind.CatchBug: return 26f;   // đủ chạy từ đầu vườn tới, vồ hụt 1 lần rồi vồ lại
                case HabitKind.Toilet: return 36f;   // tỏ ý 8 giây + chạy ra + đào, ngồi, lấp (16 giây cũ hay bị cắt giữa chừng)
                case HabitKind.SandPlay: return 34f;
                case HabitKind.Drink: return 16f;
                case HabitKind.BushDry: return BathMood.BushDrySeconds;
                case HabitKind.ShowWatch:
                case HabitKind.ShowPeekTree:
                case HabitKind.ShowHideBush:
                case HabitKind.ShowHideCorner: return ShowSeconds;
                default: return 10f;
            }
        }

        /// <summary>Bé kêu gì khi bắt đầu tập tính.</summary>
        public static VoiceMood VoiceOf(HabitKind k)
        {
            switch (k)
            {
                case HabitKind.ChaseButterfly:
                case HabitKind.PounceLeaf:
                case HabitKind.PawWater:
                case HabitKind.ChaseTail: return VoiceMood.Surprise;
                case HabitKind.Prowl:
                case HabitKind.Sunbathe:
                case HabitKind.CoilShade:
                case HabitKind.RollGrass: return VoiceMood.Content;
                case HabitKind.BellyUp: return VoiceMood.Ask;
                case HabitKind.SandPlay:
                case HabitKind.HideBush: return VoiceMood.Happy;
                case HabitKind.WaterCrops: return VoiceMood.Content;
                case HabitKind.SowSeeds: return VoiceMood.Content;
                case HabitKind.HarvestCrops: return VoiceMood.Happy;
                case HabitKind.CatchBug: return VoiceMood.Surprise;
                case HabitKind.Toilet: return VoiceMood.Ask;
                case HabitKind.Drink: return VoiceMood.Ask;
                case HabitKind.BushDry: return VoiceMood.Content;
                case HabitKind.ShowWatch: return VoiceMood.Surprise;
                case HabitKind.ShowPeekTree: return VoiceMood.Ask;
                case HabitKind.ShowHideBush:
                case HabitKind.ShowHideCorner: return VoiceMood.Sad;
                case HabitKind.ClawTree:
                case HabitKind.CircleTree:
                case HabitKind.PerchTree:
                case HabitKind.SkyLoop:
                case HabitKind.Zoomies: return VoiceMood.Happy;
                default: return VoiceMood.Talk;
            }
        }
    }
}
