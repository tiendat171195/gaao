using System;
using System.Collections.Generic;
using System.Globalization;

namespace PawAI.Battle
{
    /// <summary>1 đòn trong sổ chiêu (Phase 16.3).</summary>
    public sealed class SkillBookEntry
    {
        public MoveKind Move;
        public string Name;

        /// <summary>Cách ra đòn ("chạm nhanh 1 cái", "vẽ dấu mũ ∧"...).</summary>
        public string How;

        /// <summary>Hình cần vẽ (None = đòn không vẽ hình).</summary>
        public Shape Shape;

        /// <summary>Ô chiêu vẽ hình (0..2 = chiêu hệ, 3 = Tuyệt chiêu), -1 = đòn không vẽ.</summary>
        public int Slot = -1;

        /// <summary>Tác dụng (chữ ngắn).</summary>
        public string Effect;

        public bool Unlocked;

        /// <summary>Chưa mở: mở khi bé lên giai đoạn nào (Child / Teen / Adult).</summary>
        public string UnlockAt;

        public bool Learned;
        public int Progress, Needed;

        /// <summary>Sao thuần thục 0..3 (chỉ đòn vẽ hình, đã thuộc mới có sao).</summary>
        public int Stars;

        public bool Drawn => Shape != Shape.None;
    }

    /// <summary>1 mục mẹo trong sổ chiêu: tên + cách làm + tác dụng.</summary>
    public sealed class SkillTip
    {
        public string Name, How, Effect;
    }

    /// <summary>
    /// Sổ chiêu của bé (Phase 16.3, C# thuần): mọi đòn theo thứ tự dạy ở sân tập (cắn, húc, bổ xuống, 3 chiêu hệ, Tuyệt chiêu) kèm
    /// cách ra đòn (hình vẽ theo hệ của bé), tác dụng, mở lúc nào, đã thuộc chưa, sao thuần thục; 4 đòn có tên; cách thủ + khắc chế.
    /// Số liệu lấy từ BattleConfig / ElementSkills nên chỉnh luật là sổ tự đổi theo.
    /// </summary>
    public static class SkillBook
    {
        /// <summary>Tên giai đoạn (số EvolutionStage) để ghi "mở khi lên ...".</summary>
        public static string StageName(int stage)
        {
            switch (stage)
            {
                case 0: return "Baby";
                case 1: return "Child";
                case 2: return "Teen";
                case 3: return "Adult";
                default: return "Ultimate";
            }
        }

        /// <summary>Số kiểu Việt: 0,15 / 1,6 / 2.</summary>
        /// <summary>Phase 19: nối phần riêng của loài vào câu tác dụng ("; loài: 3 nhát liền").</summary>
        private static string Extra(string speciesPart) => string.IsNullOrEmpty(speciesPart) ? "" : "; " + speciesPart;

        public static string Num(float v) => v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>Giai đoạn mở ô chiêu vẽ hình: chiêu hệ 1 = Child, 2 = Teen, 3 + Tuyệt chiêu = Adult.</summary>
        public static int UnlockStage(int slot) => slot == 0 ? 1 : slot == 1 ? 2 : 3;

        /// <summary>
        /// Các đòn của bộ chiêu `kit` theo thứ tự dạy. `progress(move)` = số lần đã tập (số = MoveKind), `stars(move)` = sao thuần thục.
        /// Bé chưa có hệ: chiêu riêng (V) + Tuyệt chiêu (Z) như luật cũ, không có chiêu hệ 2 / 3.
        /// </summary>
        public static List<SkillBookEntry> Moves(BattleKit kit, Func<int, int> progress, Func<int, int> stars, int needed, BattleConfig cfg = null)
        {
            cfg = cfg ?? new BattleConfig();
            var list = new List<SkillBookEntry>();
            foreach (MoveKind m in BattleSession.LessonOrder)
            {
                int slot = BattleSession.SlotOf(m);
                if (slot >= 0 && SkillGestures.Drawn(kit.Element, slot) == Shape.None) continue;   // chưa có hệ: không có chiêu hệ 2 / 3
                int done = Math.Max(0, progress?.Invoke((int)m) ?? 0);
                var e = new SkillBookEntry
                {
                    Move = m, Slot = slot, Needed = needed, Progress = Math.Min(done, needed), Learned = done >= needed, Unlocked = true,
                };
                switch (m)
                {
                    case MoveKind.Quick:   // Phase 19: tên + nét riêng theo loài (cào đôi, mổ liên hoàn, táp nanh độc...)
                        e.Name = SpeciesSkills.QuickName(kit);
                        e.How = "chạm nhanh 1 cái";
                        e.Effect = "nhanh nhất (lấy đà " + Num(cfg.WindupSeconds[0]) + " giây); trúng " + cfg.FlurryHits + " lần liền = Liên hoàn trảo" +
                                   Extra(SpeciesSkills.QuickExtra(kit));
                        break;
                    case MoveKind.Heavy:
                        e.Name = SpeciesSkills.HeavyName(kit);
                        e.How = "giữ ngón tay rồi thả (giữ lâu = mạnh hơn)";
                        e.Effect = "sát thương ×" + Num(cfg.MoveMultiplier[1]) + ", cắt đòn đang vung, bắt được đối thủ đang nhảy (×" + Num(cfg.AntiAirFactor) +
                                   " + kéo xuống); giữ đủ lực = Bổ núi phá thế đỡ" + Extra(SpeciesSkills.HeavyExtra(kit));
                        break;
                    case MoveKind.Dive:
                        e.Name = SpeciesSkills.DiveName(kit);
                        e.How = "vuốt lên để nhảy, rồi vuốt xuống (hoặc chạm)";
                        e.Effect = "×" + Num(cfg.DivePower) + ", phá thế đỡ, né được; trúng rồi đánh tiếp ngay = Sao băng" + Extra(SpeciesSkills.DiveExtra(kit));
                        break;
                    default:
                    {
                        SkillSpec spec = FormSkills.SlotSpec(kit, slot);   // Phase 20: chiêu riêng của dạng Loài × Hệ
                        // bé chưa có hệ (chưa tiến hóa vào hệ): Chiêu riêng (V) từ Child, Tuyệt chiêu (Z) theo giai đoạn — không có ô chiêu hệ
                        e.Unlocked = spec != null || kit.Element == BattleElement.None && (slot == 0 ? kit.HasSpecial : slot == 3 && kit.HasUltimate);
                        if (spec == null) spec = Preview(kit, slot, cfg);
                        e.Shape = SkillGestures.Drawn(kit.Element, slot);
                        e.Name = spec.Name;
                        e.How = "vẽ " + ShapeBook.Name(e.Shape);
                        e.Effect = (string.IsNullOrEmpty(spec.Story) ? "" : spec.Story + " — ") + ElementSkills.Describe(spec) +
                                   (m == MoveKind.Ultimate ? "; cần đầy Nộ" : "");
                        if (!e.Unlocked) e.UnlockAt = StageName(UnlockStage(slot));
                        if (e.Learned) e.Stars = Math.Max(1, Math.Min(3, stars?.Invoke((int)m) ?? 1));
                        break;
                    }
                }
                list.Add(e);
            }
            return list;
        }

        /// <summary>Chiêu của ô `slot` khi bé chưa lớn tới (để sổ ghi trước tên + tác dụng) — theo đúng dạng Loài × Hệ (Phase 20).</summary>
        private static SkillSpec Preview(BattleKit kit, int slot, BattleConfig cfg)
        {
            if (kit.Element == BattleElement.None)
                return new SkillSpec
                {
                    Name = slot == 3 ? "Tuyệt chiêu" : "Chiêu riêng", Windup = cfg.WindupSeconds[slot == 3 ? 3 : 2], Power = cfg.MoveMultiplier[slot == 3 ? 3 : 2],
                };
            return FormSkills.PreviewSpec(kit, slot);
        }

        /// <summary>4 đòn có tên (combo): nối đúng thứ tự thì đòn cuối mạnh hơn hẳn + chữ to trên màn.</summary>
        public static List<SkillTip> Signatures(BattleConfig cfg = null)
        {
            cfg = cfg ?? new BattleConfig();
            return new List<SkillTip>
            {
                new SkillTip
                {
                    Name = "Sao băng", How = "nhảy → bổ xuống trúng → cắn / húc ngay (trong " + Num(cfg.MeteorSeconds) + " giây)",
                    Effect = "đòn đó ×" + Num(cfg.MeteorFactor) + " + hất văng",
                },
                new SkillTip
                {
                    Name = "Phản công", How = "né sát lúc đòn tới (né đẹp) → đánh trả ngay (trong " + Num(cfg.CounterBoostSeconds) + " giây)",
                    Effect = "×" + Num(cfg.CounterBoostFactor) + " + chắc chắn chí mạng; kẻ đánh hụt bị hở " + Num(cfg.WhiffOpenSeconds) + " giây",
                },
                new SkillTip
                {
                    Name = "Liên hoàn trảo", How = "cắn trúng " + cfg.FlurryHits + " lần liền (không chen đòn khác, không bị trúng đòn)",
                    Effect = "lần thứ " + cfg.FlurryHits + " ×" + Num(cfg.FlurryFactor) + " + hất văng",
                },
                new SkillTip
                {
                    Name = "Bổ núi", How = "giữ ngón tay tới khi vòng sáng quanh ngón tay chuyển cam rồi thả",
                    Effect = "húc phá thế đỡ, trúng đủ sát thương",
                },
            };
        }

        /// <summary>3 cách thủ (đỡ, nhảy, né) — mỗi cách tránh được đòn nào, thua đòn nào.</summary>
        public static List<SkillTip> Defenses(BattleConfig cfg = null)
        {
            cfg = cfg ?? new BattleConfig();
            return new List<SkillTip>
            {
                new SkillTip
                {
                    Name = "Đỡ", How = "vuốt xuống",
                    Effect = "chỉ mất " + Num(cfg.GuardDamageFactor * 100f) + "% máu; đỡ sát lúc đòn tới (" + Num(cfg.ParryWindowSeconds) +
                             " giây cuối) = phản đòn; bổ xuống và Bổ núi phá được thế đỡ",
                },
                new SkillTip
                {
                    Name = "Nhảy", How = "vuốt lên",
                    Effect = Num(cfg.JumpSeconds) + " giây trên không: cắn + chiêu dưới đất trượt qua chân; húc, Tuyệt chiêu, bổ xuống và chiêu bắt trên không vẫn trúng",
                },
                new SkillTip
                {
                    Name = "Né", How = "vuốt ngang (trái / phải)",
                    Effect = Num(cfg.DodgeSeconds) + " giây né mọi đòn trừ Tuyệt chiêu + chiêu cuốn hút (Xoáy nước); né sát lúc đòn tới = né đẹp → Phản công",
                },
            };
        }

        /// <summary>Bảng khắc chế (đòn nào thắng đòn nào).</summary>
        public static readonly string[] Counters =
        {
            "Nhảy thắng cắn + chiêu dưới đất",
            "Húc thắng nhảy (kéo xuống đất)",
            "Né thắng húc, bổ xuống và hầu hết chiêu",
            "Đỡ thắng cắn, húc thường, chiêu (đỡ sát = phản đòn)",
            "Bổ xuống + Bổ núi thắng đỡ",
            "Tuyệt chiêu + Xoáy nước không né được — chỉ đỡ",
        };
    }

    /// <summary>Kết quả 1 lần luyện vẽ (Phase 16.3).</summary>
    public struct PracticeResult
    {
        /// <summary>Trận thật nhận ra đúng chiêu đang luyện.</summary>
        public bool Recognized;

        /// <summary>Giống mẫu bao nhiêu (0..1, chỉ so với hình đang luyện).</summary>
        public float Score;

        /// <summary>Hình trận thật nhận ra (None = không ra hình nào).</summary>
        public Shape Got;

        /// <summary>Thao tác trận thật nhận ra (chạm, vuốt thẳng, vẽ hình...).</summary>
        public SwipeKind Kind;

        /// <summary>Hệ số đòn nếu ra chiêu (0,85..1,3 — vẽ càng giống càng mạnh).</summary>
        public float Quality;

        /// <summary>1..3 sao khi nhận ra (theo hệ số đòn), 0 = chưa nhận ra.</summary>
        public int Stars;

        /// <summary>Lời khuyên ngắn.</summary>
        public string Tip;
    }

    /// <summary>
    /// Chấm 1 lần vẽ để luyện (Phase 16.3, C# thuần): dùng đúng TouchRecognizer của trận nên "nhận ra" ở đây = trận thật nhận ra.
    /// Sai thì đoán vì sao: nét thẳng quá (thành vuốt), chạm chứ chưa vẽ, vẽ chậm, vẽ nhỏ, giống hình khác của hệ.
    /// </summary>
    public static class GesturePractice
    {
        /// <summary>Hình vẽ nhỏ hơn bấy nhiêu điểm ảnh (ở 160 dpi) thì nhắc vẽ to hơn.</summary>
        public const float MinSizePx = 150f;

        /// <summary>Sao theo hệ số đòn của nét vẽ: từ 1,2 = 3 sao, từ 1,02 = 2 sao, còn lại 1 sao.</summary>
        public static int Stars(float quality) => quality >= 1.2f - 1e-4f ? 3 : quality >= 1.02f - 1e-4f ? 2 : 1;

        public static string StarText(int stars) => new string('★', Math.Max(0, Math.Min(3, stars))) + new string('☆', 3 - Math.Max(0, Math.Min(3, stars)));

        public static PracticeResult Check(IList<SwipePoint> stroke, BattleElement element, int slot, TouchRecognizer rec)
        {
            var res = new PracticeResult();
            Shape target = SkillGestures.Drawn(element, slot);
            if (target == Shape.None)
            {
                res.Tip = "Chiêu này không cần vẽ";
                return res;
            }
            rec = rec ?? new TouchRecognizer();
            SwipeResult r = rec.Recognize(stroke, element);
            res.Kind = r.Kind;
            res.Quality = r.Quality;
            res.Got = SkillGestures.ShapeOf(r, element);
            res.Recognized = r.IsValid && res.Got == target;
            float size = 0f;
            if (stroke != null && stroke.Count > 1)
            {
                var pts = new List<GPoint>(stroke.Count);
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (SwipePoint p in stroke)
                {
                    pts.Add(new GPoint(p.X, p.Y));
                    minX = Math.Min(minX, p.X);
                    maxX = Math.Max(maxX, p.X);
                    minY = Math.Min(minY, p.Y);
                    maxY = Math.Max(maxY, p.Y);
                }
                GestureMatcher.Best(pts, new[] { target }, out float score);
                res.Score = Math.Max(0f, score);
                size = Math.Max(maxX - minX, maxY - minY) / Math.Max(0.5f, rec.DpiScale);
            }
            if (res.Recognized)
            {
                res.Stars = Stars(r.Quality);
                res.Tip = res.Stars == 3 ? "Tuyệt đẹp!" : res.Stars == 2 ? "Đẹp! Vẽ giống mẫu hơn chút nữa là 3 sao" : "Nhận ra rồi! Vẽ giống mẫu hơn để đòn mạnh hơn";
                return res;
            }
            switch (r.Kind)
            {
                case SwipeKind.Tap:
                case SwipeKind.Hold:
                    res.Tip = "Kéo ngón tay vẽ hình, đừng chỉ chạm";
                    return res;
                case SwipeKind.Jump:
                case SwipeKind.Down:
                case SwipeKind.Dodge:
                    res.Tip = "Nét thẳng quá — thành vuốt " + (r.Kind == SwipeKind.Jump ? "lên" : r.Kind == SwipeKind.Down ? "xuống" : "ngang") +
                              ". Vẽ đủ các góc / vòng của " + ShapeBook.Name(target);
                    return res;
            }
            if (r.Fail == SwipeFail.TooSlow) res.Tip = "Vẽ nhanh hơn (dưới 2 giây)";
            else if (size > 0f && size < MinSizePx) res.Tip = "Vẽ to hơn (khoảng nửa màn hình)";
            else if (res.Got != Shape.None) res.Tip = "Giống " + ShapeBook.Name(res.Got) + " quá — vẽ lại theo mẫu " + ShapeBook.Name(target);
            else res.Tip = "Chưa giống " + ShapeBook.Name(target) + " — vẽ rõ góc, đúng hình mẫu";
            return res;
        }
    }
}
