using System;

namespace PawAI.Garden
{
    /// <summary>Các đoạn của lễ tiến hóa ~10 giây (chạm bé trong kén).</summary>
    public enum CeremonyPhase { Idle = 0, Gather = 1, Spin = 2, Flash = 3, Reveal = 4 }

    /// <summary>Việc View cần làm ngay trong khung hình này.</summary>
    public enum CeremonyStep { None = 0, Evolve = 1, Done = 2 }

    /// <summary>Lễ tiến hóa bắt đầu: giữ thẻ "bé đã thành ..." + dòng báo chiêu mới lại cho tới khi lễ xong.</summary>
    public readonly struct EvolutionCeremonyStarted { }

    /// <summary>Lễ tiến hóa xong: hiện thẻ chúc mừng đang chờ.</summary>
    public readonly struct EvolutionCeremonyDone { }

    /// <summary>
    /// Đồng hồ lễ tiến hóa (C# thuần, có test). Dat: "làm thêm hiệu ứng tiến hóa khoảng 10s, xong sau đó mới thông báo".
    /// 0–3s lụa sáng tụ về bé · 3–7,5s lụa cuốn quanh bé, cánh sen sáng mọc rồi dựng lên quanh bé, bé sáng dần theo nhịp thở · 7,5–8,6s sáng rực nhất (bé đổi hình
    /// ở giây 8) · 8,6–10s hoa nở, hiện hình mới. Hết 10s mới báo (Done), thẻ chúc mừng hiện sau đó. Hình: <see cref="EvolutionBloom"/>.
    /// </summary>
    public sealed class EvolutionCeremony
    {
        public const float Duration = 10f;
        public const float SpinAt = 3f;
        public const float FlashAt = 7.5f;
        public const float EvolveAt = 8f;
        public const float RevealAt = 8.6f;

        public bool Running { get; private set; }
        public float T { get; private set; }
        public bool Evolved { get; private set; }

        public CeremonyPhase Phase =>
            !Running ? CeremonyPhase.Idle
            : T < SpinAt ? CeremonyPhase.Gather
            : T < FlashAt ? CeremonyPhase.Spin
            : T < RevealAt ? CeremonyPhase.Flash
            : CeremonyPhase.Reveal;

        /// <summary>0..1 cả lễ.</summary>
        public float Progress => Running ? Clamp01(T / Duration) : 0f;

        /// <summary>0..1 trong đoạn hiện tại (để View nội suy).</summary>
        public float PhaseProgress
        {
            get
            {
                switch (Phase)
                {
                    case CeremonyPhase.Gather: return Clamp01(T / SpinAt);
                    case CeremonyPhase.Spin: return Clamp01((T - SpinAt) / (FlashAt - SpinAt));
                    case CeremonyPhase.Flash: return Clamp01((T - FlashAt) / (RevealAt - FlashAt));
                    case CeremonyPhase.Reveal: return Clamp01((T - RevealAt) / (Duration - RevealAt));
                    default: return 0f;
                }
            }
        }

        /// <summary>
        /// Bé đang sáng bao nhiêu (0..1): thở sáng nhanh dần trong đoạn xoáy, sáng hẳn quanh giây 8, tắt dần lúc hiện hình mới.
        /// Nhịp nhanh nhất dưới 3 lần / giây (26/12: trước tới 16 lần / giây, chớp gắt nhức mắt và không an toàn cho người nhạy với ánh chớp).
        /// </summary>
        public float WhiteAmount
        {
            get
            {
                switch (Phase)
                {
                    case CeremonyPhase.Gather: return 0.15f * PhaseProgress;
                    case CeremonyPhase.Spin:
                        float p = PhaseProgress;
                        double cycles = 0.5 * (T - SpinAt) + 0.21 * (T - SpinAt) * (T - SpinAt);   // 0,5 → 2,4 nhịp/giây
                        float wave = 0.5f + 0.5f * (float)Math.Sin(cycles * Math.PI * 2.0);
                        return Clamp01(0.15f + p * 0.62f + wave * (0.12f + 0.14f * p));
                    case CeremonyPhase.Flash: return 1f;
                    case CeremonyPhase.Reveal: return 1f - PhaseProgress;
                    default: return 0f;
                }
            }
        }

        /// <summary>Bắt đầu lễ (đang chạy thì false).</summary>
        public bool Start()
        {
            if (Running) return false;
            Running = true;
            T = 0f;
            Evolved = false;
            return true;
        }

        /// <summary>Thôi giữa chừng (thú mất / rời vườn).</summary>
        public void Cancel()
        {
            Running = false;
            T = 0f;
        }

        /// <summary>
        /// Chạy thêm `dt` giây. Evolve đúng 1 lần khi qua giây 8 (khung hình dài vẫn không bỏ sót),
        /// Done 1 lần khi hết 10 giây. Khung hình dài qua cả hai mốc: lần này Evolve, lần sau Done.
        /// </summary>
        public CeremonyStep Tick(float dt)
        {
            if (!Running) return CeremonyStep.None;
            if (dt > 0f && !float.IsNaN(dt)) T += dt;
            if (!Evolved && T >= EvolveAt)
            {
                Evolved = true;
                return CeremonyStep.Evolve;
            }
            if (Evolved && T >= Duration)
            {
                Running = false;
                return CeremonyStep.Done;
            }
            return CeremonyStep.None;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
