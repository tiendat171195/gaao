using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>20 chiêu vẽ của bé (G96). Số cố định: nằm trong file lưu và gói tin mạng, chỉ được thêm vào cuối.</summary>
    public enum SkillId : byte
    {
        None = 0,
        Slam = 1, Bolt = 2, Toss = 3, Gather = 4, Leaf = 5, Flurry = 6, Mend = 7, Thorns = 8, Roar = 9, Net = 10,
        Twister = 11, Guard = 12, Element = 13, Mine = 14, Ultimate = 15, Oasis = 16, Rain = 17, Might = 18, Freeze = 19, Spirit = 20,
    }

    /// <summary>Chiêu để làm gì.</summary>
    public enum SkillType { Attack = 0, Control = 1, Guard = 2, Heal = 3, Trap = 4, Boost = 5 }

    /// <summary>1 chiêu trong sách: hình phải vẽ, tên, việc nó làm, hồi bao lâu, học ở màn nào.</summary>
    public sealed class SkillInfo
    {
        public SkillId Id;
        public Shape Shape;
        public SkillType Type;

        /// <summary>Tên chung / 1 chữ trên lá bùa / 1 câu nói nó làm gì.</summary>
        public string Name, Word, Deed;

        /// <summary>Hồi chiêu khi săn / khi đấu 1vs1 và Leo tháp (giây). 0 = không hồi theo giây (Tuyệt chiêu: cần đầy Nộ).</summary>
        public float HuntCooldown, DuelCooldown;

        /// <summary>Màn dạy chiêu này (map 1.., màn 1..): thắng màn đó lần đầu là học được. Map 0 = biết sẵn.</summary>
        public int Map, Stage;

        /// <summary>Chiêu theo hệ: cần bé đã tiến hóa vào hệ.</summary>
        public bool Elemental => Map >= SkillBook.ElementMap;

        /// <summary>Số thứ tự màn dạy chiêu (0..99), -1 = biết sẵn.</summary>
        public int Lesson => Map <= 0 ? -1 : (Map - 1) * SkillBook.StagesPerMap + Stage - 1;

        public int Bit => 1 << (int)Id;
        public string LessonCode => Map <= 0 ? "" : Map + "-" + Stage;
    }

    /// <summary>
    /// Sách chiêu (G96, Dat 27/12: "Skill unlock từ nét đơn giản tới phức tạp... giới hạn ở khoảng 20 skill"): bé khởi đầu chỉ biết chữ V; quái ở màn nào
    /// đội hình MỚI thì thắng màn đó là bé học được chiêu của hình đó. Map 1–3 dạy 9 chiêu không hệ; từ map 4 (bé đã tiến hóa vào hệ) dạy 10 chiêu mang hệ
    /// của bé. Săn quái dùng mọi chiêu đã học; 1vs1 và Leo tháp mang đi <see cref="LoadoutSize"/> chiêu.
    /// Bộ chiêu của 1 bé = 1 số nguyên, bit thứ n = <see cref="SkillId"/> n.
    /// </summary>
    public static class SkillBook
    {
        public const int StagesPerMap = 10, Maps = 10, LoadoutSize = 6;

        /// <summary>Map đầu tiên cần bé có hệ (chiêu hệ bắt đầu từ đây).</summary>
        public const int ElementMap = 4;

        private static readonly SkillInfo[] Table =
        {
            S(SkillId.Slam, Shape.V, SkillType.Attack, "Vồ Nện", "NỆN", "nhảy tới nện cả đám ở mũi nhọn", 3.5f, 2.4f, 0, 0),
            S(SkillId.Bolt, Shape.Z, SkillType.Attack, "Tia Sét", "SÉT", "sét nhảy từ con này sang con kia", 6f, 6f, 1, 2),
            S(SkillId.Toss, Shape.Caret, SkillType.Control, "Hất Tung", "HẤT", "hất tung cả đám, choáng một lúc", 7f, 8f, 1, 5),
            S(SkillId.Gather, Shape.Circle, SkillType.Control, "Vòng Gom", "GOM", "gom cả đàn vào giữa rồi xoáy cào", 5f, 8f, 1, 8),
            S(SkillId.Leaf, Shape.U, SkillType.Guard, "Khiên Lá", "KHIÊN", "lá che quanh mình, đỡ hơn nửa đòn", 13f, 12f, 2, 2),
            S(SkillId.Flurry, Shape.W, SkillType.Attack, "Cào Liên Hoàn", "CÀO", "cào liền 4 nhát quanh nét vẽ", 8f, 7f, 2, 5),
            S(SkillId.Mend, Shape.Heart, SkillType.Heal, "Hồi Sức", "HỒI", "liếm vết thương, hồi máu ngay", 20f, 16f, 2, 8),
            S(SkillId.Thorns, Shape.Triangle, SkillType.Trap, "Bẫy Gai", "GAI", "đặt 3 bẫy gai, quái giẫm vào là nổ", 11f, 9f, 3, 2),
            S(SkillId.Roar, Shape.M, SkillType.Attack, "Tiếng Gầm", "GẦM", "gầm một tiếng, cả đám quanh mình bật ra", 10f, 7f, 3, 5),
            S(SkillId.Net, Shape.Square, SkillType.Trap, "Bẫy Lưới", "LƯỚI", "giăng lưới to, quái dính vào là bị trói", 14f, 13f, 3, 8),
            S(SkillId.Twister, Shape.Spiral, SkillType.Attack, "Lốc", "LỐC", "gọi lốc xoáy hệ cuốn cả đàn", 12f, 10f, 4, 1),
            S(SkillId.Guard, Shape.Infinity, SkillType.Guard, "Khiên Hệ", "KHIÊN HỆ", "bật thế thủ riêng của hệ", 15f, 0f, 4, 4),
            S(SkillId.Element, Shape.Fish, SkillType.Attack, "Chiêu Hệ", "CHIÊU HỆ", "tung chiêu lớn của hệ", 12f, 0f, 4, 8),
            S(SkillId.Mine, Shape.Hourglass, SkillType.Trap, "Bẫy", "BẪY HỆ", "chôn 1 quả bẫy hệ, nổ rất to", 14f, 11f, 5, 3),
            S(SkillId.Ultimate, Shape.Star, SkillType.Attack, "Tuyệt Chiêu", "TUYỆT CHIÊU", "đầy Nộ thì tung được Tuyệt chiêu", 0f, 0f, 6, 1),
            S(SkillId.Oasis, Shape.Spring, SkillType.Heal, "Suối Hồi", "SUỐI", "mở vòng suối, đứng trong đó hồi máu dần", 24f, 20f, 6, 6),
            S(SkillId.Rain, Shape.Crown, SkillType.Attack, "Mưa", "MƯA", "mưa 7 phát xuống đầu quái", 17f, 13f, 7, 5),
            S(SkillId.Might, Shape.Clover, SkillType.Boost, "Bốn Lá", "MẠNH", "mọi đòn mạnh hơn hẳn trong 8 giây", 24f, 18f, 8, 4),
            S(SkillId.Freeze, Shape.Gem, SkillType.Control, "Ngưng Đọng", "NGƯNG", "cả bãi đứng im 3 giây", 28f, 20f, 9, 3),
            S(SkillId.Spirit, Shape.CatFace, SkillType.Attack, "Linh Miêu", "LINH MIÊU", "gọi mèo thần chạy quanh cào giúp 6 giây", 30f, 20f, 10, 1),
        };

        private static SkillInfo S(SkillId id, Shape s, SkillType t, string name, string word, string deed, float hunt, float duel, int map, int stage) =>
            new SkillInfo { Id = id, Shape = s, Type = t, Name = name, Word = word, Deed = deed, HuntCooldown = hunt, DuelCooldown = duel, Map = map, Stage = stage };

        /// <summary>Mọi chiêu, theo thứ tự học (nét đơn giản tới phức tạp).</summary>
        public static IReadOnlyList<SkillInfo> All => Table;

        public static int Count => Table.Length;

        public static SkillInfo Get(SkillId id)
        {
            int i = (int)id - 1;
            return i >= 0 && i < Table.Length ? Table[i] : null;
        }

        public static SkillInfo OfShape(Shape s)
        {
            foreach (SkillInfo k in Table)
                if (k.Shape == s) return k;
            return null;
        }

        /// <summary>Màn thứ `index` (0..99) dạy chiêu nào. null = màn này không dạy chiêu mới.</summary>
        public static SkillInfo TaughtAt(int index)
        {
            foreach (SkillInfo k in Table)
                if (k.Lesson >= 0 && k.Lesson == index) return k;
            return null;
        }

        public static int Bit(SkillId id) => 1 << (int)id;
        public static bool Has(int moves, SkillId id) => (moves & Bit(id)) != 0;

        /// <summary>9 chiêu không hệ + V / cả 20 chiêu.</summary>
        public static readonly int Common = MaskWhere(k => !k.Elemental), Everything = MaskWhere(k => true);

        private static int MaskWhere(Func<SkillInfo, bool> want)
        {
            int m = 0;
            foreach (SkillInfo k in Table)
                if (want(k)) m |= k.Bit;
            return m;
        }

        /// <summary>Các hình (bit theo <see cref="HuntGlyph.Bit"/>) của bộ chiêu này.</summary>
        public static int Shapes(int moves)
        {
            int m = 0;
            foreach (SkillInfo k in Table)
                if ((moves & k.Bit) != 0) m |= HuntGlyph.Bit(k.Shape);
            return m;
        }

        /// <summary>Bé (hệ + tuổi) dùng được những chiêu nào trong `moves`: chưa tiến hóa vào hệ thì chưa dùng được chiêu hệ.</summary>
        public static int Allowed(int moves, BattleKit kit) => moves & (kit.HasElement ? Everything : Common);

        /// <summary>Đã học: chữ V + mọi chiêu mà màn dạy nó đã thắng. cleared(i) = màn thứ i đã có sao.</summary>
        public static int Learned(Func<int, bool> cleared)
        {
            int m = Bit(SkillId.Slam);
            foreach (SkillInfo k in Table)
                if (k.Lesson >= 0 && cleared(k.Lesson)) m |= k.Bit;
            return m;
        }

        public static int CountOf(int moves)
        {
            int n = 0;
            for (int m = moves & Everything; m != 0; m &= m - 1) n++;
            return n;
        }

        /// <summary>Thứ tự nên mang đi đấu khi người chơi chưa tự chọn: đánh, thủ, hồi máu đủ cả rồi mới tới chiêu khác.</summary>
        private static readonly SkillId[] Pick =
        {
            SkillId.Slam, SkillId.Ultimate, SkillId.Element, SkillId.Guard, SkillId.Twister, SkillId.Mend, SkillId.Leaf, SkillId.Flurry, SkillId.Bolt,
            SkillId.Roar, SkillId.Toss, SkillId.Rain, SkillId.Thorns, SkillId.Gather, SkillId.Mine, SkillId.Net, SkillId.Oasis, SkillId.Spirit, SkillId.Might, SkillId.Freeze,
        };

        /// <summary>
        /// Bộ mang đi đấu: giữ những chiêu người chơi đã chọn mà bé còn dùng được; còn chỗ trống thì tự thêm chiêu nên mang (đủ LoadoutSize hoặc hết chiêu).
        /// `chosen` = 0: tự chọn cả bộ.
        /// </summary>
        public static int Loadout(int chosen, int learned, BattleKit kit)
        {
            int can = Allowed(learned, kit), m = Trim(chosen & can);
            foreach (SkillId id in Pick)
            {
                if (CountOf(m) >= LoadoutSize) break;
                if ((can & Bit(id)) == 0 || (m & Bit(id)) != 0) continue;
                if (id == SkillId.Leaf && Has(m, SkillId.Guard) && CountOf(can) > LoadoutSize) continue;   // đã có khiên hệ thì nhường chỗ
                m |= Bit(id);
            }
            return m;
        }

        /// <summary>Nhiều hơn LoadoutSize chiêu thì bỏ bớt từ chiêu học sau (gói tin lạ, file lưu hỏng).</summary>
        public static int Trim(int moves)
        {
            int m = 0, n = 0;
            foreach (SkillInfo k in Table)
            {
                if ((moves & k.Bit) == 0) continue;
                if (++n > LoadoutSize) break;
                m |= k.Bit;
            }
            return m;
        }

        /// <summary>Bộ chiêu nhận từ mạng / dữ liệu lạ: bỏ chiêu bé này không dùng được, quá 6 thì cắt, trống thì bộ thường của tuổi đó.</summary>
        public static int Safe(int moves, BattleKit kit)
        {
            int m = Trim(Allowed(moves & Everything, kit));
            return m != 0 ? m : Loadout(0, Typical(kit.Stage), kit);
        }

        /// <summary>Bé cỡ tuổi này thường đã học tới đâu (người chơi ảo, bé nhiễm bóng, đo cân bằng).</summary>
        public static int Typical(int stage)
        {
            int until = stage <= 0 ? 8 : stage == 1 ? 18 : stage == 2 ? 30 : stage == 3 ? 56 : 100;
            return Learned(i => i < until);
        }

        /// <summary>Chữ của loại chiêu.</summary>
        public static string TypeName(SkillType t)
        {
            switch (t)
            {
                case SkillType.Control: return "Khống chế";
                case SkillType.Guard: return "Phòng thủ";
                case SkillType.Heal: return "Hồi máu";
                case SkillType.Trap: return "Bẫy";
                case SkillType.Boost: return "Tăng sức";
                default: return "Tấn công";
            }
        }

        private static readonly string[] ElementWord = { "", "Lửa", "Nước", "Ánh Sáng", "Thép", "Bóng Tối" };

        /// <summary>Tên chiêu của đúng bé này: chiêu hệ thì mang tên hệ của bé (bé chưa có hệ: tên chung, không lộ hệ sắp tới).</summary>
        public static string NameOf(SkillId id, BattleKit kit)
        {
            SkillInfo k = Get(id);
            if (k == null) return "";
            if (!k.Elemental || !kit.HasElement) return k.Name;
            switch (id)
            {
                case SkillId.Guard: return HuntSkills.Defense(kit)?.Name ?? k.Name;
                case SkillId.Element: return HuntSkills.Special(kit)?.Name ?? k.Name;
                case SkillId.Ultimate: return HuntSkills.Ultimate(kit)?.Name ?? k.Name;
                case SkillId.Twister:
                case SkillId.Mine:
                case SkillId.Rain: return k.Name + " " + ElementWord[(int)kit.Element];
                default: return k.Name;
            }
        }

        // ------------------------------------------------------------------ đòn (săn quái và đấu cùng khuôn, số riêng)

        /// <summary>Thêm tác dụng của hệ: Lửa đốt, Nước chậm, Ánh Sáng choáng, Thép xuyên giáp, Bóng Tối hút máu + dễ chí mạng.</summary>
        public static HuntSkillDef Infuse(HuntSkillDef s, BattleElement e)
        {
            s.Element = e;
            switch (e)
            {
                case BattleElement.Fire: s.BurnSeconds = 3f; s.BurnPower = 0.2f; break;
                case BattleElement.Water: s.SlowSeconds = 2.5f; break;
                case BattleElement.Light: s.StunSeconds = Math.Max(s.StunSeconds, 0.6f); break;
                case BattleElement.Steel: s.ArmorPierce = 0.5f; break;
                case BattleElement.Shadow: s.CritBonus += 25f; s.LifeSteal = 0.1f; break;
            }
            return s;
        }

        /// <summary>Hình đòn của mưa / bẫy theo hệ (dùng lại hiệu ứng đã có).</summary>
        public static HuntLook FallLook(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return HuntLook.Meteor;
                case BattleElement.Water: return HuntLook.Bubble;
                case BattleElement.Light: return HuntLook.Pillar;
                case BattleElement.Steel: return HuntLook.Hammer;
                case BattleElement.Shadow: return HuntLook.Clones;
                default: return HuntLook.Shockwave;
            }
        }

        /// <summary>Khiên lá (chung cho săn và đấu, đấu thì chỉnh thêm).</summary>
        public static HuntDefenseDef LeafGuard() =>
            new HuntDefenseDef { Name = "Khiên Lá", Seconds = 4f, Cooldown = 13f, DamageTaken = 0.45f, ShieldFrac = 0.06f };
    }
}
