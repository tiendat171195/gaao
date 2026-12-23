using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Độ cao mặt đất vườn cho mọi View (Phase 21): vườn không còn phẳng y = 0 — đồ vật, bé, đom đóm, vũng nước, camera, chạm đất
    /// đều hỏi ở đây. GardenScenery gắn địa hình lúc dựng vườn; chưa có (vườn kiểu cũ / màn khác) thì coi như phẳng ở y = 0.
    /// </summary>
    public static class GardenGround
    {
        /// <summary>Địa hình vườn đang dùng (null = phẳng).</summary>
        public static GardenTerrain Terrain { get; set; }

        public static float Height(float x, float z) => Terrain != null ? Terrain.StandHeight(x, z) : 0f;   // trên cầu gỗ = mặt ván

        public static float Height(Vector3 p) => Height(p.x, p.z);

        /// <summary>Điểm `p` đặt lên mặt đất (giữ x, z), cao thêm `up` m.</summary>
        public static Vector3 Snap(Vector3 p, float up = 0f) => new Vector3(p.x, Height(p.x, p.z) + up, p.z);

        /// <summary>Phiến đá lát sân / lối mòn: x, z, bán kính, độ cao mặt đá (GardenScenery ghi lúc dựng vườn).</summary>
        public static List<Vector4> Stones { get; } = new List<Vector4>();

        /// <summary>Đặt món đáy rộng `radius` m xuống `p`: có phiến đá lát bên dưới thì nằm trên mặt đá (không bị đá đâm xuyên đáy đĩa).</summary>
        public static Vector3 Rest(Vector3 p, float radius)
        {
            float y = p.y;
            foreach (Vector4 s in Stones)
            {
                float dx = s.x - p.x, dz = s.y - p.z, r = s.z + radius;
                if (dx * dx + dz * dz < r * r && s.w - p.y < 0.12f) y = Mathf.Max(y, s.w);
            }
            return new Vector3(p.x, y, p.z);
        }

        /// <summary>Đổi toạ độ logic (x, z) sang thế giới, nằm trên mặt đất vườn (thay cho ToWorld(y) của vườn phẳng cũ).</summary>
        public static Vector3 ToGarden(this NVec2 p, float up = 0f) => new Vector3(p.X, Height(p.X, p.Y) + up, p.Y);

        /// <summary>Mặt nước hồ (m). Không có địa hình: rất thấp (không có nước).</summary>
        public static float WaterLevel => Terrain != null ? Terrain.WaterLevel : -100f;

        /// <summary>Độ sâu nước tại điểm (0 = trên cạn).</summary>
        public static float WaterDepth(Vector3 p) => Terrain != null ? Terrain.WaterDepth(p.ToGround()) : 0f;

        /// <summary>Có nước ở điểm này không (hồ / suối); `surface` = độ cao mặt nước.</summary>
        public static bool Water(Vector3 p, out float surface)
        {
            surface = -100f;
            return Terrain != null && Terrain.WaterSurface(p.ToGround(), out surface);
        }

        /// <summary>Nằm trong lòng hồ không.</summary>
        public static bool InPond(Vector3 p) => Terrain != null && Terrain.Pond.Contains(p.ToGround());
    }
}
