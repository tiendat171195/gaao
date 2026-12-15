using System;

namespace PawAI.Battle
{
    /// <summary>1 lệnh 1vs1 máy chủ đã chốt: áp vào trước bước mô phỏng `Tick`, của bên `Side` (theo máy chủ).</summary>
    public struct DuelInput
    {
        public int Tick;
        public int Side;
        public DuelCommand Command;
    }

    /// <summary>Máu 2 bên (theo bên máy chủ) sau khi máy chủ chạy xong `Ticks` bước: để sửa nếu máy này lỡ lệch số lẻ.</summary>
    public struct HpCheck
    {
        public int Ticks;
        public float Hp0;
        public float Hp1;
    }

    /// <summary>
    /// Nhịp 1 trận 1vs1 qua máy chủ riêng (bản cài ở PawAI.Online). Máy chủ chạy trận thật (<c>DuelMatch</c>) và quyết định kết quả;
    /// máy này chạy lại đúng các bước máy chủ đã chạy, với đúng các lệnh máy chủ đã chốt của cả 2 bên
    /// (cùng seed, cùng chỉ số tới từng bit) => 2 máy + máy chủ ra cùng 1 trận mà không cần gửi cả trạng thái.
    /// Bên (0 / 1) ở đây là bên theo máy chủ (= bên trong <see cref="DuelSimulation"/> trên máy).
    /// </summary>
    public interface IDuelFeed
    {
        /// <summary>Mình là bên nào ở máy chủ (0 / 1).</summary>
        int ServerSide { get; }

        ulong Seed { get; }

        /// <summary>Thời lượng trận (giây) máy chủ dùng; 0 = mặc định của <see cref="DuelConfig"/>.</summary>
        float DurationSeconds { get; }

        /// <summary>Chỉ số bên `serverSide`, đúng từng bit như máy chủ dùng.</summary>
        HunterStats StatsOf(int serverSide);

        /// <summary>Bộ chiêu (hệ + giai đoạn + loài) của bên đó, dựng từ đúng dữ liệu máy chủ gửi.</summary>
        BattleKit KitOf(int serverSide);

        /// <summary>Máy chủ đã bắt đầu chạy trận (cả 2 bên đã vào màn đấu, hoặc hết giờ chờ).</summary>
        bool Started { get; }

        /// <summary>Số bước máy chủ đã chạy xong: bước 0 .. ConfirmedTicks - 1 đã chốt.</summary>
        int ConfirmedTicks { get; }

        /// <summary>Lệnh đã chốt kế tiếp (theo đúng thứ tự máy chủ áp vào), chưa lấy ra.</summary>
        bool TryPeekInput(out DuelInput input);
        void PopInput();

        /// <summary>Số máu máy chủ báo kế tiếp, chưa lấy ra.</summary>
        bool TryPeekHp(out HpCheck check);
        void PopHp();

        /// <summary>Máy chủ báo hết trận: hết ở bước nào, ai thắng (theo bên máy chủ), vì sao (ko / time / left).</summary>
        bool Ended { get; }
        int EndTick { get; }
        BattleOutcome EndOutcome { get; }
        string EndReason { get; }

        /// <summary>Mất kết nối giữa trận (máy chủ tính là bỏ cuộc = thua).</summary>
        bool Lost { get; }

        /// <summary>Màn đấu đã dựng xong, sẵn sàng đánh.</summary>
        void Ready();

        /// <summary>Gửi 1 lệnh của mình lên máy chủ (máy chủ chốt bước nào thì 2 máy áp ở bước đó).</summary>
        void SendCommand(DuelCommand command);

        /// <summary>Bỏ cuộc giữa trận.</summary>
        void Leave();
    }

    /// <summary>Đổi bên / kết quả giữa "theo máy chủ" và "của mình", kiểm số đọc từ mạng.</summary>
    public static class FeedSides
    {
        public static int Local(int serverSide, int mySide) => serverSide == mySide ? 0 : 1;

        /// <summary>Kết quả theo máy chủ → theo mình (Win0 = mình thắng).</summary>
        public static BattleOutcome Local(BattleOutcome serverOutcome, int mySide)
        {
            if (mySide == 0 || serverOutcome == BattleOutcome.Ongoing || serverOutcome == BattleOutcome.Draw) return serverOutcome;
            return serverOutcome == BattleOutcome.Win0 ? BattleOutcome.Win1 : BattleOutcome.Win0;
        }

        /// <summary>Kiểm tra số đọc từ mạng: lỗi thì trả giá trị an toàn (NaN / vô cực làm hỏng cả trận).</summary>
        public static float Finite(float v, float fallback) => float.IsNaN(v) || float.IsInfinity(v) ? fallback : v;

        public static int Clamp(int v, int min, int max) => Math.Max(min, Math.Min(max, v));

        /// <summary>Mặt nạ đòn đã thuộc gửi qua mạng (sân tập vuốt cũ): bit i = MoveKind i.</summary>
        public const int LearnedBits = (1 << BattleSimulation.MoveCount) - 1;

        public static bool[] Learned(int mask)
        {
            var a = new bool[BattleSimulation.MoveCount];
            for (int i = 0; i < a.Length; i++) a[i] = (mask & (1 << i)) != 0;
            return a;
        }

        public static int Mask(bool[] learned)
        {
            int m = 0;
            if (learned != null)
                for (int i = 0; i < learned.Length && i < BattleSimulation.MoveCount; i++)
                    if (learned[i]) m |= 1 << i;
            return m;
        }

        /// <summary>Chỉ số trận vuốt → chỉ số 1vs1 (cùng 5 số).</summary>
        public static HunterStats Hunter(FighterStats s) => new HunterStats { Hp = s.Hp, Atk = s.Atk, Def = s.Def, Spd = s.Spd, Crit = s.Crit };

        /// <summary>Chỉ số đọc từ mạng: số hỏng / âm thì về giá trị an toàn (máu ≥ 1, tốc ≥ 1 để không chia cho 0).</summary>
        public static HunterStats Safe(HunterStats s) => new HunterStats
        {
            Hp = Math.Max(1f, Finite(s.Hp, 1f)),
            Atk = Math.Max(0f, Finite(s.Atk, 0f)),
            Def = Math.Max(0f, Finite(s.Def, 0f)),
            Spd = Math.Max(1f, Finite(s.Spd, 1f)),
            Crit = Math.Max(0f, Math.Min(100f, Finite(s.Crit, 0f))),
        };
    }
}
