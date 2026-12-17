using System;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Mặt của model 3D lúc nghỉ đang nhìn về đâu (Dat 17/12: "model từ teen trở lên bị cứng phần cổ, ngước cố định qua trái").
    /// Tool gen 3D hay ra mèo ngoái đầu sẵn: Cat_Teen quay trái ~30°, Adult 16–30°, Ultimate 9–16° (Baby thẳng). Bộ xương dò tự động
    /// đặt xương đầu thẳng nên game coi dáng ngoái đó là "nhìn thẳng": mọi lúc bé đều ngoái trái, nhìn theo gì cũng lệch 1 góc.
    /// Đo hướng mặt từ 2 mắt (đã dò sẵn trong file mí mắt Resources/Pets/Lids): trục ngang = mắt trái → mắt phải, hướng nhìn = pháp tuyến
    /// 2 mắt. Chuyển động (QuadMotion.SolveHead) xoay bù ngược lại, chia cho cổ + đầu, nên lúc nghỉ bé nhìn thẳng, ngoái được cả 2 bên.
    /// C# thuần, test được ngoài Unity.
    /// </summary>
    public static class HeadAim
    {
        /// <summary>Mèo nhìn thẳng tự nhiên hơi cúi bấy nhiêu độ (model Baby đo được ~3°): không bù phần này.</summary>
        public const float NaturalPitch = 3f;

        /// <summary>Giới hạn bù (đo sai thì không bẻ đầu quá đà): quay ngang, cúi / ngửa, nghiêng.</summary>
        public const float MaxYaw = 40f, MaxPitch = 10f, MaxRoll = 8f;

        /// <summary>Cúi / ngửa đo từ pháp tuyến mắt kém chắc hơn quay ngang: chỉ bù bấy nhiêu phần.</summary>
        public const float PitchTrust = 0.7f;

        /// <summary>Lệch dưới mức này (độ) coi như thẳng — model Baby giữ nguyên.</summary>
        public const float Deadzone = 2f;

        /// <summary>
        /// Hướng mặt lúc nghỉ so với thẳng (đã kẹp): quay ngang (+ = sang phải, +X), cúi (+ = cúi xuống), nghiêng (+ = mắt phải cao hơn).
        /// `a`, `b` = tâm 2 mắt, `na`, `nb` = pháp tuyến 2 mắt (toạ độ model: +Y lên, +Z hướng mặt). false = dữ liệu hỏng (2 mắt trùng nhau...).
        /// </summary>
        public static bool Measure(Vector3 a, Vector3 b, Vector3 na, Vector3 nb, out float yaw, out float pitch, out float roll)
        {
            yaw = pitch = roll = 0f;
            Vector3 left = a.X <= b.X ? a : b, right = a.X <= b.X ? b : a;
            Vector3 across = right - left;
            Vector3 n = na + nb;
            if (across.LengthSquared() < 1e-8f || n.LengthSquared() < 1e-8f || !Finite(across) || !Finite(n)) return false;
            across = Vector3.Normalize(across);
            Vector3 fwd = n - Vector3.Dot(n, across) * across;   // hướng nhìn vuông góc với trục 2 mắt
            if (fwd.LengthSquared() < 1e-8f) return false;
            fwd = Vector3.Normalize(fwd);
            if (fwd.Z < 0.2f) return false;   // mặt quay ra sau: dò mắt sai

            float yawEyes = MathF.Atan2(-across.Z, across.X) * Rad;   // trục mắt xoay bao nhiêu quanh Y
            float yawLook = MathF.Atan2(fwd.X, fwd.Z) * Rad;
            float y = 0.5f * (yawEyes + yawLook);
            float p = -MathF.Asin(Math.Clamp(fwd.Y, -1f, 1f)) * Rad;   // + = cúi
            float r = MathF.Asin(Math.Clamp(across.Y, -1f, 1f)) * Rad;

            yaw = Math.Clamp(y, -MaxYaw, MaxYaw);
            pitch = Math.Clamp(p - NaturalPitch, -MaxPitch, MaxPitch) * PitchTrust;
            roll = Math.Clamp(r, -MaxRoll, MaxRoll);
            if (MathF.Abs(yaw) < Deadzone) yaw = 0f;
            if (MathF.Abs(pitch) < Deadzone) pitch = 0f;
            if (MathF.Abs(roll) < Deadzone) roll = 0f;
            return true;
        }

        /// <summary>Hướng mặt lúc nghỉ dạng quaternion (Identity = nhìn thẳng). QuadMotion nhân nghịch đảo vào hướng đầu mong muốn.</summary>
        public static Quaternion FaceRest(Vector3 a, Vector3 b, Vector3 na, Vector3 nb)
        {
            if (!Measure(a, b, na, nb, out float yaw, out float pitch, out float roll)) return Quaternion.Identity;
            return MotionMath.Euler(pitch, yaw, roll);
        }

        /// <summary>Hướng mặt lúc nghỉ từ file mí mắt (cần đúng 2 mắt); không có thì Identity.</summary>
        public static Quaternion FaceRest(EyeLidData lids)
        {
            if (lids == null || lids.Eyes.Count != 2) return Quaternion.Identity;
            EyeLidData.Eye e0 = lids.Eyes[0], e1 = lids.Eyes[1];
            return FaceRest(e0.Center, e1.Center, e0.Normal, e1.Normal);
        }

        private const float Rad = 180f / MathF.PI;

        private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
    }
}
