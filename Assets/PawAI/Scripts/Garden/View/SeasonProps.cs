using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>Đồ bày theo mùa (G118): gắn model của mùa này vào các chỗ đã chừa, đổi mùa thì thay. Món nào mùa nào: <see cref="SeasonAssets"/>.</summary>
    public sealed class SeasonProps
    {
        private readonly List<KeyValuePair<Transform, int>> _at = new List<KeyValuePair<Transform, int>>();
        private PawAI.Core.YearSeason? _shown;
        private bool _set;

        /// <param name="spot">Món thứ mấy trong 4 món của mùa.</param>
        public void Add(Transform holder, int spot)
        {
            if (holder != null) _at.Add(new KeyValuePair<Transform, int>(holder, spot));
            _set = false;
        }

        public void Show(PawAI.Core.YearSeason? season)
        {
            if (_set && _shown == season) return;
            _set = true;
            _shown = season;
            foreach (KeyValuePair<Transform, int> a in _at)
            {
                if (a.Key == null) continue;
                for (int i = a.Key.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(a.Key.GetChild(i).gameObject);
                string slot = SeasonAssets.PropAt(season, a.Value);
                if (slot != null) PropModels.Mount(slot, a.Key);
            }
        }
    }
}
