// Đo cân bằng Săn quái (Phase 11.3, bản đồ 3 chương × 6 màn từ Phase 24): bot chơi từng màn ở 3 mức tay nghề (vụng 0,3 / khá 0,5 / giỏi 0,8).
// Bé dùng bộ chiêu đúng giai đoạn (Baby: chỉ tự cắn; Child: + đạn hệ + chiêu hệ; Teen: + thủ; Adult: + Tuyệt chiêu), hệ Lửa.
// Mỗi ô: % thắng / % máu còn lại khi thắng / số giây trung bình 1 lần săn.
// Kiểu vẽ đường (G70, chương 1): thêm chữ "ve" ở đầu → bảng riêng (thắng / máu / giây / số nét mỗi 10 giây / con mỗi nét quét / giây trống dài nhất...).
//   cd Tools/HuntBalance && dotnet run -c Release -- [số lần mỗi màn, mặc định 40] [bé lớn hơn / nhỏ hơn giai đoạn vùng: 1 / -1] [hệ: Fire/Water/Light/Steel/Shadow]
using System;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

static class Program
{
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "ve")
        {
            PathTable.Run(args);
            return;
        }
        var cfg = GameConfig.CreateDefault();
        var adv = new AdventureConfig();
        float[] skills = { 0.3f, 0.5f, 0.8f };
        int runs = args.Length > 0 ? int.Parse(args[0]) : 40;
        int petShift = args.Length > 1 ? int.Parse(args[1]) : 0;   // bé lớn hơn / nhỏ hơn giai đoạn vùng
        BattleElement element = args.Length > 2 ? Enum.Parse<BattleElement>(args[2]) : BattleElement.Fire;
        for (int r = 0; r < adv.ChapterStages.Length; r++)
        {
            Console.Write("chương " + (r + 1) + ":");
            for (int n = 1; n <= 6; n++)
            {
                EvolutionStage stage = adv.ChapterStages[r][n - 1];
                int ps = Math.Max(0, Math.Min(4, (int)stage + petShift));
                AdultForm form = ps >= 3 ? (AdultForm)(int)element : AdultForm.None;
                PetStats pet = StatsRules.Compute((EvolutionStage)ps, form, 1f, cfg.Stats);
                var kit = new BattleKit(ps == 0 ? BattleElement.None : element, ps, (int)Species.Cat, 0);
                PetStats m = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
                float f = adv.StageFactors[n - 1];
                m.Hp *= f; m.Atk *= f; m.Def *= f; m.Spd *= f;
                HuntPlan plan = HuntPlan.Create(r, n, n == 6, m);
                if (n == 1 || n == 4) Console.Write("\n  [bé " + (EvolutionStage)ps + "]");
                Console.Write("  " + (r + 1) + "-" + n + " " + plan.Goal + ":");
                foreach (float sk in skills)
                {
                    int wins = 0; float hp = 0f, time = 0f;
                    for (int i = 0; i < runs; i++)
                    {
                        var sim = new HuntSimulation(plan, HunterStats.From(pet), (ulong)(1000 + i * 7919 + n * 31 + r * 101), null, kit);
                        var bot = new HuntBot(sk, (ulong)(77 + i));
                        HuntOutcome o = HuntBot.Play(sim, bot, out float left);
                        time += sim.Time;
                        if (o == HuntOutcome.Won) { wins++; hp += sim.ScoreHp01; }
                    }
                    Console.Write(" " + (100 * wins / runs).ToString().PadLeft(3) + "%/" + (wins > 0 ? (hp / wins * 100).ToString("0") : "-").PadLeft(2) + "hp/" + (time / runs).ToString("0") + "s");
                }
            }
            Console.WriteLine();
        }
    }
}
