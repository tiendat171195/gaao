using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Phase 16.3 — sổ chiêu (của màn đấu hình nộm kiểu cũ; từ 25/12 không còn lối vào): mọi đòn của bé theo thứ tự dạy, cách ra đòn (hình vẽ theo hệ),
    /// tác dụng, đã thuộc / sao thuần thục, 4 đòn có tên, cách thủ + khắc chế; mỗi chiêu vẽ hình có nút Luyện vẽ (bảng vẽ chấm từng lần,
    /// có chế độ ẩn mẫu để tự nhớ). Chỉ nối UI với SkillBook / GesturePractice / EvolutionService.
    /// </summary>
    public static partial class SceneFlow
    {
        private static readonly string[] SkillTabs = { "Chiêu của bé", "Đòn có tên", "Cách thủ" };
        private static int _skillTab;

        public static void OpenSkillBook(int tab = 0)
        {
            if (Garden == null || InFight || _services == null) return;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet)
            {
                GardenUi.Toast("Chưa có bé để ghi sổ chiêu");
                return;
            }
            var evo = _services.Get<EvolutionService>();
            BattleKit kit = BattleSession.KitOf(evo);
            int needed = pets.Config.Evolution.PracticeToLearn;
            _skillTab = Mathf.Clamp(tab, 0, SkillTabs.Length - 1);
            List<SkillBookEntry> moves = SkillBook.Moves(kit, evo.SkillProgress, evo.MasteryStars, needed);
            var rows = new List<BookRow>();
            switch (_skillTab)
            {
                case 1: SignatureRows(rows); break;
                case 2: DefenseRows(rows); break;
                default: MoveRows(rows, moves, kit); break;
            }
            int unlocked = moves.FindAll(m => m.Unlocked).Count, learned = moves.FindAll(m => m.Unlocked && m.Learned).Count;
            string sub = (kit.Element == BattleElement.None ? "Chưa có hệ" : "Hệ " + ElementSkills.ElementName(kit.Element)) + " · " +
                         SkillBook.StageName(kit.Stage) + " · thuộc " + learned + "/" + unlocked + " đòn đã mở";
            GardenUi.ShowBook("Sổ chiêu của " + pets.Current.Name, sub, unlocked > 0 ? learned / (float)unlocked : 0f, SkillTabs, _skillTab, rows,
                              OpenSkillBook);
        }

        private static void MoveRows(List<BookRow> rows, List<SkillBookEntry> moves, BattleKit kit)
        {
            rows.Add(BookRow.Head("Đòn cơ bản (bé nào cũng có)"));
            bool elementHead = false, ultHead = false;
            foreach (SkillBookEntry e in moves)
            {
                if (e.Drawn && e.Move != MoveKind.Ultimate && !elementHead)
                {
                    elementHead = true;
                    rows.Add(BookRow.Head(kit.Element == BattleElement.None ? "Chiêu riêng (bé chưa có hệ)" : "Chiêu hệ " + ElementSkills.ElementName(kit.Element)));
                }
                if (e.Move == MoveKind.Ultimate && !ultHead)
                {
                    ultHead = true;
                    rows.Add(BookRow.Head("Tuyệt chiêu"));
                }
                string state = !e.Unlocked ? "Mở khi bé lên " + e.UnlockAt
                             : e.Learned ? "Đã thuộc" + (e.Drawn ? " · thuần thục " + GesturePractice.StarText(e.Stars) : "")
                             : "Đang học " + e.Progress + "/" + e.Needed + " lần ở sân tập";
                var row = new BookRow
                {
                    Text = e.Name + " — " + e.How + "\n" + e.Effect + "\n" + state,
                    Dim = !e.Unlocked,
                    Fill = e.Unlocked && !e.Learned ? e.Progress / (float)Math.Max(1, e.Needed) : -1f,
                };
                if (e.Drawn)
                {
                    int slot = e.Slot;
                    row.Button = "Luyện vẽ";
                    row.Pressed = () => OpenDrawPad(kit, slot);
                }
                rows.Add(row);
            }
            rows.Add(BookRow.Line("Đòn chưa thuộc chỉ mạnh 80%. Học ở sân tập: chạm hình nộm ▸ Huấn luyện, mỗi đòn 10 lần. Sao thuần thục tăng khi bạn " +
                                  "tự vẽ đẹp trong trận (bé tự đánh không tính). Vẽ càng giống mẫu, đòn càng mạnh.", true));
        }

        private static void SignatureRows(List<BookRow> rows)
        {
            rows.Add(BookRow.Head("Đòn có tên — nối đúng thì đòn cuối mạnh hơn hẳn"));
            foreach (SkillTip t in SkillBook.Signatures()) rows.Add(BookRow.Line(t.Name + "\nCách: " + t.How + "\nĐược: " + t.Effect));
            rows.Add(BookRow.Line("Đòn có tên hiện chữ to giữa màn. Đối thủ cũng dùng được — để ý né / nhảy cho khéo.", true));
        }

        private static void DefenseRows(List<BookRow> rows)
        {
            rows.Add(BookRow.Head("Cách thủ"));
            foreach (SkillTip t in SkillBook.Defenses()) rows.Add(BookRow.Line(t.Name + " — " + t.How + "\n" + t.Effect));
            rows.Add(BookRow.Head("Khắc chế"));
            foreach (string c in SkillBook.Counters) rows.Add(BookRow.Line(c));
        }

        /// <summary>Bảng luyện vẽ 1 chiêu: vẽ theo mẫu (hoặc ẩn mẫu để tự nhớ), trận thật nhận ra thì được sao + lời khen, sai thì nói vì sao.</summary>
        private static void OpenDrawPad(BattleKit kit, int slot)
        {
            Shape shape = SkillGestures.Drawn(kit.Element, slot);
            if (shape == Shape.None) return;
            SkillBookEntry entry = SkillBook.Moves(kit, null, null, 1).Find(x => x.Slot == slot);
            var ghost = new List<Vector2>();
            foreach (GPoint p in ShapeBook.Template(shape)) ghost.Add(new Vector2(p.X, p.Y));
            float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            var rec = new TouchRecognizer(new TouchConfig(), dpi);
            var pts = new List<SwipePoint>();
            int ok = 0, tries = 0, streak = 0;
            string name = entry != null ? entry.Name : ShapeBook.Name(shape);
            string help = "Vẽ " + ShapeBook.Name(shape) + " ở đâu cũng được · bắt đầu ở chấm xanh · vẽ ngược chiều cũng được" +
                          (entry != null && !entry.Unlocked ? "\n(chiêu mở khi bé lên " + entry.UnlockAt + " — luyện trước cho nhớ)" : "");
            GardenUi.ShowDrawPad("Luyện vẽ: " + name, help, ghost, samples =>
            {
                pts.Clear();
                foreach (DrawSample d in samples) pts.Add(new SwipePoint(d.Pos.x, d.Pos.y, d.Time));
                PracticeResult r = GesturePractice.Check(pts, kit.Element, slot, rec);
                tries++;
                if (r.Recognized)
                {
                    ok++;
                    streak++;
                }
                else streak = 0;
                return new DrawVerdict
                {
                    Ok = r.Recognized,
                    Text = (r.Recognized ? GesturePractice.StarText(r.Stars) + "  " : "") + r.Tip,
                    Count = "Đúng " + ok + "/" + tries + (streak >= 3 ? " · liền " + streak + " lần!" : ""),
                };
            }, new[] { "Chiêu khác", "Về sổ chiêu" }, i =>
            {
                if (i == 0) OpenDrawPad(kit, NextDrawnSlot(kit, slot));
                else OpenSkillBook(0);
            });
        }

        /// <summary>Ô chiêu vẽ hình kế tiếp của bộ chiêu (vòng lại; cả chiêu chưa mở để luyện trước).</summary>
        private static int NextDrawnSlot(BattleKit kit, int slot)
        {
            for (int k = 1; k <= 4; k++)
            {
                int s = (slot + k) % 4;
                if (SkillGestures.Drawn(kit.Element, s) != Shape.None) return s;
            }
            return slot;
        }
    }
}
