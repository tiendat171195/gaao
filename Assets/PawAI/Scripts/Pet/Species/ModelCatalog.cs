using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Tên file model 3D theo tiến hóa (Phase 22): mỗi loài 12 model trong Resources/Pets/Species/
    ///   &lt;Loài&gt;_Baby, &lt;Loài&gt;_Teen (chưa có hệ, cả loài dùng chung; Child dùng model Baby, to hơn + mập hơn 1 chút)
    ///   &lt;Loài&gt;_Adult_&lt;Hệ&gt; × 5, &lt;Loài&gt;_Ultimate_&lt;Hệ&gt; × 5 (Hệ = Fire / Water / Light / Steel / Shadow).
    /// Ví dụ Mèo Hỏa Ngục trưởng thành: Cat_Adult_Fire. DNA của từng con (màu lông, màu mắt, cỡ đầu, độ dài chân) và dáng theo cách nuôi
    /// (mập, săn chắc, cỡ thân) được thêm lên model lúc chạy, nên 1 file dùng cho mọi con cùng loài, cùng giai đoạn, cùng hệ.
    /// </summary>
    public static class ModelCatalog
    {
        public static readonly EvolutionStage[] Stages =
            { EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult, EvolutionStage.Ultimate };

        public static readonly AdultForm[] Forms = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };

        /// <summary>Giai đoạn có chia hệ (Adult, Ultimate).</summary>
        public static bool HasForm(EvolutionStage s) => s >= EvolutionStage.Adult;

        /// <summary>Tên file đúng cho (loài, giai đoạn, hệ). Giai đoạn chưa chia hệ thì bỏ hệ; Adult / Ultimate chưa có hệ thì cũng bỏ.</summary>
        public static string Name(Species species, EvolutionStage stage, AdultForm form)
        {
            string n = species + "_" + stage;
            return HasForm(stage) && form != AdultForm.None ? n + "_" + form : n;
        }

        /// <summary>Child không có model riêng (Dat chốt 11/12): dùng model Baby, game phóng to theo giai đoạn + mập hơn 1 chút.</summary>
        public static EvolutionStage ModelStage(EvolutionStage s) => s == EvolutionStage.Child ? EvolutionStage.Baby : s;

        /// <summary>Thân tròn thêm khi dùng model Baby cho Child.</summary>
        public const float ChildExtraGirth = 0.06f;

        /// <summary>Hệ số phóng model khi dùng model của giai đoạn khác: cỡ giai đoạn cần / cỡ giai đoạn của file.</summary>
        public static float Rescale(EvolutionStage want, EvolutionStage file) => BlueprintBuilder.StageScale(want) / BlueprintBuilder.StageScale(file);

        /// <summary>Thân tròn thêm (0 = giữ nguyên) khi dùng model giai đoạn `file` cho giai đoạn `want`.</summary>
        public static float ExtraGirth(EvolutionStage want, EvolutionStage file) =>
            want == EvolutionStage.Child && file == EvolutionStage.Baby ? ChildExtraGirth : 0f;

        /// <summary>Đọc giai đoạn từ tên file (vd "Cat_Adult_Fire" → Adult); không đọc được thì trả `fallback`.</summary>
        public static EvolutionStage StageOf(string file, EvolutionStage fallback)
        {
            if (string.IsNullOrEmpty(file)) return fallback;
            string[] parts = file.Split('_');
            for (int i = 1; i < parts.Length; i++)
                foreach (EvolutionStage s in Stages)
                    if (parts[i] == s.ToString()) return s;
            return fallback;
        }

        /// <summary>Hệ đọc từ tên file ("Cat_Adult_Fire_Cool" → Fire); không có thì None.</summary>
        public static AdultForm FormOf(string file)
        {
            if (!string.IsNullOrEmpty(file))
                foreach (string part in file.Split('_'))
                    foreach (AdultForm f in Forms)
                        if (part == f.ToString()) return f;
            return AdultForm.None;
        }

        /// <summary>Model có vây lưng / vương miện / bờm cứng: nằm ngửa hẳn thì cắm xuống đất, nên chỉ nằm nghiêng phơi bụng.</summary>
        public static bool HardBack(string file) =>
            file != null && (file.IndexOf("_Ultimate_", System.StringComparison.Ordinal) >= 0 || file.IndexOf("_Adult_Water", System.StringComparison.Ordinal) >= 0);

        /// <summary>Đuôi tên của model làm riêng cho 1 hướng hình ảnh (không bắt buộc có): Cat_Teen_Cute, Cat_Adult_Fire_Cool...</summary>
        public const string CuteSuffix = "_Cute", CoolSuffix = "_Cool";

        public static bool IsStyled(string file) =>
            file != null && (file.EndsWith(CuteSuffix, System.StringComparison.Ordinal) || file.EndsWith(CoolSuffix, System.StringComparison.Ordinal));

        /// <summary>
        /// Như <see cref="Candidates(Species, EvolutionStage, AdultForm)"/> nhưng xét phong cách trước: bé nghiêng hẳn về 1 hướng (từ 0,5) thì thử
        /// model riêng của hướng đó ở đúng giai đoạn + hệ; chưa có file thì dùng model chung (được nắn + tô theo phong cách).
        /// </summary>
        public static List<string> Candidates(Species species, EvolutionStage stage, AdultForm form, PetStyle style)
        {
            List<string> list = Candidates(species, stage, form);
            const float lean = 0.5f;
            string exact = list[0];
            bool cool = style.Cool >= lean, cute = style.Cute >= lean;
            if (cute) list.Insert(0, exact + CuteSuffix);
            if (cool) list.Insert(style.Cool >= style.Cute ? 0 : cute ? 1 : 0, exact + CoolSuffix);
            return list;
        }

        /// <summary>12 tên file của 1 loài (đủ bộ).</summary>
        public static List<string> FullSet(Species species)
        {
            var list = new List<string>();
            foreach (EvolutionStage s in Stages)
                if (s == EvolutionStage.Child) continue;
                else if (HasForm(s))
                    foreach (AdultForm f in Forms) list.Add(Name(species, s, f));
                else list.Add(Name(species, s, AdultForm.None));
            return list;
        }

        /// <summary>
        /// Thứ tự tìm model (chưa làm đủ 12 model thì dùng tạm model gần nhất của loài đó):
        /// đúng file → cùng hệ ở giai đoạn chia hệ kia (Ultimate ↔ Adult) → giai đoạn chưa chia hệ gần nhất (lớn trước) →
        /// cùng giai đoạn hệ khác → mọi model còn lại của loài. Không trùng tên.
        /// </summary>
        public static List<string> Candidates(Species species, EvolutionStage stage, AdultForm form)
        {
            var list = new List<string>();
            void Add(string n)
            {
                if (!list.Contains(n)) list.Add(n);
            }

            stage = ModelStage(stage);
            Add(Name(species, stage, form));
            if (HasForm(stage) && form != AdultForm.None)
                Add(Name(species, stage == EvolutionStage.Adult ? EvolutionStage.Ultimate : EvolutionStage.Adult, form));

            // giai đoạn gần nhất theo khoảng cách; bằng nhau thì ưu tiên giai đoạn lớn hơn (model gần dáng trưởng thành hơn)
            var order = new List<EvolutionStage>(Stages);
            order.Sort((a, b) =>
            {
                int da = System.Math.Abs((int)a - (int)stage), db = System.Math.Abs((int)b - (int)stage);
                return da != db ? da.CompareTo(db) : ((int)b).CompareTo((int)a);
            });
            foreach (EvolutionStage s in order)
                if (!HasForm(s) && s != EvolutionStage.Child) Add(Name(species, s, AdultForm.None));
            foreach (EvolutionStage s in order)
                if (HasForm(s))
                {
                    if (form != AdultForm.None) Add(Name(species, s, form));
                    foreach (AdultForm f in Forms) Add(Name(species, s, f));
                    Add(Name(species, s, AdultForm.None));
                }
            return list;
        }
    
        /// <summary>Model gốc để lông nhạt; khi vẽ, màu lông DNA ngả về màu hệ bao nhiêu (0 = giữ nguyên DNA).
        /// Sừng, vệt than, chóp lửa... có màu sẵn trong texture nên không bị tô.</summary>
        public static float ElementFurMix(EvolutionStage stage, AdultForm form)
        {
            if (form == AdultForm.None) return 0f;
            if (stage == EvolutionStage.Ultimate) return 0.4f;
            if (stage == EvolutionStage.Adult) return 0.3f;
            return 0f;
        }
}
}
