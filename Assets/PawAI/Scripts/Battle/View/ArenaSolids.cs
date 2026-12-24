using System.Collections.Generic;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Battle
{
    /// <summary>
    /// Báo vật cản của sân săn / sân đấu (cây, đá, cột pha lê: luật trận chỉ biết vòng tròn trên mặt đất) cho bộ chuyển động của bé,
    /// để đầu, đuôi, chân đang cào không thò qua gốc cây. Chỉ lo HÌNH; chỗ đứng của bé vẫn do luật trận quyết định.
    /// </summary>
    public static class ArenaSolids
    {
        /// <summary>Vật cản cao ngang đầu bé là đủ (cao hơn không đổi kết quả đẩy ngang).</summary>
        private const float Height = 1.6f;

        public static void Set(Vector3 center, IEnumerable<ArenaObstacle> obstacles)
        {
            var list = new List<Solid>();
            if (obstacles != null)
                foreach (ArenaObstacle o in obstacles)
                    list.Add(Solid.Post(new System.Numerics.Vector3(center.x + o.X, center.y + Height * 0.5f, center.z + o.Y), o.Radius, Height * 0.5f));
            MotionSolids.Set(list);
        }
    }
}
