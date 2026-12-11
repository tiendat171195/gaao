using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Tên file model 3D theo tiến hóa (Phase 22): mỗi loài 13 model trong Resources/Pets/Species/
    ///   &lt;Loài&gt;_Baby, &lt;Loài&gt;_Child, &lt;Loài&gt;_Teen (chưa có hệ, cả loài dùng chung)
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

        /// <summary>13 tên file của 1 loài (đủ bộ).</summary>
        public static List<string> FullSet(Species species)
        {
            var list = new List<string>();
            foreach (EvolutionStage s in Stages)
                if (HasForm(s))
                    foreach (AdultForm f in Forms) list.Add(Name(species, s, f));
                else list.Add(Name(species, s, AdultForm.None));
            return list;
        }

        /// <summary>
        /// Thứ tự tìm model (chưa làm đủ 13 model thì dùng tạm model gần nhất của loài đó):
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
                if (!HasForm(s)) Add(Name(species, s, AdultForm.None));
            foreach (EvolutionStage s in order)
                if (HasForm(s))
                {
                    if (form != AdultForm.None) Add(Name(species, s, form));
                    foreach (AdultForm f in Forms) Add(Name(species, s, f));
                    Add(Name(species, s, AdultForm.None));
                }
            return list;
        }
    }
}
