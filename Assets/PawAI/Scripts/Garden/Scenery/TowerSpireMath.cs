using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Máy quay của bản đồ tháp 3D (C# thuần): mắt, hướng nhìn, góc mở dọc (độ), tỉ lệ rộng / cao của màn.</summary>
    public struct TowerCam
    {
        public Vector3 Eye, Forward;
        public float Fov, Aspect;

        /// <summary>Chiếu 1 điểm ra màn: uv 0..1 từ góc dưới trái (tính theo hệ trục tay trái của Unity). false = ở sau lưng máy quay.</summary>
        public bool Project(Vector3 p, out Vector2 uv, out float depth)
        {
            Basis(out Vector3 right, out Vector3 up);
            Vector3 d = p - Eye;
            depth = Vector3.Dot(d, Forward);
            uv = default;
            if (depth < 0.05f) return false;
            float t = (float)Math.Tan(Fov * Pi / 360f) * depth;
            uv = new Vector2(0.5f + 0.5f * Vector3.Dot(d, right) / (t * Math.Max(0.01f, Aspect)), 0.5f + 0.5f * Vector3.Dot(d, up) / t);
            return true;
        }

        public void Basis(out Vector3 right, out Vector3 up)
        {
            right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Forward));
            up = Vector3.Cross(Forward, right);
        }
    }

    /// <summary>
    /// Hình học của bản đồ tháp 3D (22/12, Dat: "làm kiểu 3D hơn"): 100 bệ tầng xoắn quanh thân tháp tròn, mỗi tầng xoay 36° và cao thêm 1 nấc,
    /// 10 tầng đúng 1 vòng nên tầng trùm nào cũng nằm thẳng hàng. Gốc toạ độ = tâm chân tháp, y lên trên, góc 0 = +X, tăng dần = về bên phải người nhìn.
    /// Lưới (<see cref="TowerSpire"/>), camera, nhãn UI đều đọc chung các số ở đây.
    /// </summary>
    public static class TowerSpireMath
    {
        public const int PerBlock = 10, Blocks = 10, Floors = PerBlock * Blocks;

        /// <summary>Mỗi tầng xoay bao nhiêu (rad) và cao thêm bao nhiêu (m).</summary>
        public const float Turn = Pi / 5f, Rise = 1.6f;

        /// <summary>Trước tầng trùm cao thêm (chừa chỗ dưới sân thượng), sau tầng trùm cao thêm (cổng lớn).</summary>
        public const float BossGap = 0.85f, GateGap = 1.05f;

        /// <summary>Tầng 1 cao hơn mặt đất.</summary>
        public const float First = 1.75f;

        /// <summary>Bán kính thân tháp; tâm + cỡ bệ tầng thường; tâm + cỡ ban công tầng trùm; mép vòng sân thượng.</summary>
        public const float WallR = 2.2f, LedgeR = 2.9f, LedgeS = 0.82f, BalconyR = 3.2f, BalconyS = 1.4f, TerraceR = 3.05f;

        public const float BlockHeight = PerBlock * Rise + BossGap + GateGap;

        public static bool IsBoss(int floor) => floor > 0 && floor % PerBlock == 0;

        public static int BlockOf(int floor) => Math.Max(0, Math.Min(Blocks - 1, (floor - 1) / PerBlock));

        /// <summary>Mặt bệ của tầng (0 = mặt đất trước cửa tháp, 1..100).</summary>
        public static float HeightOf(int floor)
        {
            if (floor <= 0) return 0f;
            floor = Math.Min(floor, Floors);
            int b = (floor - 1) / PerBlock, k = (floor - 1) % PerBlock;
            return First + b * BlockHeight + k * Rise + (k == PerBlock - 1 ? BossGap : 0f);
        }

        /// <summary>Độ cao ở giữa 2 tầng (cuộn mượt): nối thẳng giữa 2 bệ.</summary>
        public static float Height(float floor)
        {
            floor = Clamp(floor, 0f, Floors);
            int f = Math.Min(Floors - 1, (int)floor);
            return Lerp(HeightOf(f), HeightOf(f + 1), floor - f);
        }

        public static float Angle(float floor) => (floor - 1f) * Turn - Pi * 0.5f;

        public static Vector3 Dir(float angle) => new Vector3((float)Math.Cos(angle), 0f, (float)Math.Sin(angle));

        /// <summary>Tâm mặt bệ của tầng (chỗ quái / bé đứng); tầng 0 = trước cửa tháp dưới đất.</summary>
        public static Vector3 Spot(int floor)
        {
            if (floor <= 0) return Dir(Angle(0) + 0.1f) * (LedgeR + 1.1f);
            return Dir(Angle(floor)) * (IsBoss(floor) ? BalconyR : LedgeR) + new Vector3(0f, HeightOf(floor), 0f);
        }

        /// <summary>Thân tháp của khối b nằm giữa 2 độ cao này (khối 0 từ mặt đất).</summary>
        public static float BlockLow(int b) => b <= 0 ? 0f : HeightOf(b * PerBlock);

        public static float BlockHigh(int b) => HeightOf((b + 1) * PerBlock);

        /// <summary>
        /// Máy quay nhìn vào tầng `floor` (số lẻ = đang cuộn giữa 2 tầng) sao cho mặt bệ rơi đúng điểm (u, v) trên màn (0..1).
        /// `zoom` nhân khoảng cách (nhỏ hơn 1 = áp sát). Màn hẹp thì tự lùi ra cho đủ bề ngang tháp.
        /// </summary>
        public static TowerCam Camera(float floor, float aspect, float u = 0.5f, float v = 0.5f, float zoom = 1f, float pitch = 0.3f, float turn = 0f)
        {
            const float fov = 38f, wide = 8.1f;   // bề ngang cần thấy ở tâm tháp (m): đủ 2 bệ hai bên
            float t = (float)Math.Tan(fov * Pi / 360f);
            float dist = Math.Max(16.5f, wide / (2f * t * Math.Max(0.2f, aspect)) - LedgeR);
            float boss = BossWeight(floor);
            dist = (dist + 2.2f * boss) * zoom;
            float a = Angle(floor) + turn;
            Vector3 o = Dir(a), f = -o * (float)Math.Cos(pitch) - new Vector3(0f, (float)Math.Sin(pitch), 0f);
            var c = new TowerCam { Forward = Vector3.Normalize(f), Fov = fov, Aspect = aspect };
            c.Basis(out Vector3 right, out Vector3 up);
            Vector3 at = o * Lerp(LedgeR, BalconyR, boss) + new Vector3(0f, Height(floor), 0f);
            c.Eye = at - c.Forward * dist - right * ((u * 2f - 1f) * dist * t * aspect) - up * ((v * 2f - 1f) * dist * t);
            return c;
        }

        /// <summary>0 ở tầng thường → 1 đúng tầng trùm (mượt trong khoảng 1 tầng).</summary>
        public static float BossWeight(float floor)
        {
            float d = Math.Abs(floor - (float)Math.Round(floor / PerBlock) * PerBlock);
            return floor < PerBlock * 0.5f ? 0f : Smooth(1f, 0f, d);
        }

        /// <summary>Tầng nhìn rõ trên màn từ vị trí cuộn `floor`: 1 = chính diện → 0 = khuất sau thân tháp.</summary>
        public static float Facing(int target, float floor)
        {
            float a = Math.Abs(target - floor) * Turn;
            return Smooth(2.3f, 1.25f, a);
        }
    }
}
