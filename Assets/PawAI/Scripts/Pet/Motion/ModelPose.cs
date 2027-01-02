using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Đổi tư thế của bộ chuyển động (<see cref="CreatureRig"/>) sang xương thật của model 3D: hàm há bớt, góc đầu chia sang cổ.
    /// C# thuần, dùng chung cho SpeciesAvatar và công cụ quay phim Tools/PetPreview nên phim xem trước đúng như trong game.
    /// </summary>
    public static class ModelPose
    {
        /// <summary>Hàm của model 3D há bằng chừng này của góc đặt ra. Hồi hàm còn ăn cả mõm trên thì phải giữ 0,35; từ 2/1 <see cref="HeadRig"/> chia hàm đúng dưới đường miệng nên há rộng được.</summary>
        public const float JawKeep = 0.7f;

        /// <summary>Miệng đang há bao nhiêu (0..1), để vẽ lòng miệng vào dải da bị kéo giãn.</summary>
        public static float MouthOpen(CreatureRig rig, int jaw) =>
            jaw < 0 ? 0f : Clamp01(2f * MathF.Acos(Math.Min(1f, Math.Abs(rig.Local[jaw].W))) * (180f / Pi) * JawKeep / 16f);

        /// <summary>Phần xoay của đầu chia sang cổ (cổ cong theo, không còn "cổ cứng" chỉ có đầu quay).</summary>
        public const float NeckShare = 0.4f;

        /// <summary>Xoay cục bộ của xương i cho model 3D; share = phần góc đầu còn phải chia sang cổ (<see cref="CreatureMotion.NeckShareLeft"/>).</summary>
        public static Quaternion Local(CreatureRig rig, int i, int neck, int head, int jaw, float share = NeckShare)
        {
            Quaternion q = rig.Local[i];
            if (i == jaw) return Slerp(Quaternion.Identity, q, JawKeep);
            if (share <= 0f) return q;
            if (i == head && neck >= 0) return Slerp(Quaternion.Identity, q, 1f - share);
            if (i == neck && head >= 0) return Quaternion.Normalize(q * Slerp(Quaternion.Identity, rig.Local[head], share));
            return q;
        }

        /// <summary>Xương cha dài gấp `length` lần theo 1 trục → độ dời phải nhân bấy nhiêu mới ra đúng mét; cỡ hỏng (0, NaN, vô cực) thì coi như 1.</summary>
        public static float Shrink(float length) => length > 1e-4f && float.IsFinite(length) ? 1f / length : 1f;

        /// <summary>Chép cả tư thế sang 1 bộ xương khác cùng cây rồi tính thuận (để bọc da ngoài Unity).</summary>
        public static void Copy(CreatureRig from, CreatureRig to, float share = NeckShare)
        {
            int neck = from[SpeciesBones.Neck], head = from[SpeciesBones.Head], jaw = from["jaw"];
            for (int i = 0; i < from.Count; i++)
            {
                to.Local[i] = Local(from, i, neck, head, jaw, share);
                to.Offset[i] = from.Offset[i];
            }
            to.Fk();
        }
    }
}
