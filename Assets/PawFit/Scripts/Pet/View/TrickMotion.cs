using UnityEngine;

namespace PawFit.Pet.View
{
    /// <summary>Tư thế cộng thêm khi bé làm 1 trò (Phase 12.2): dời / xoay cả thân, gập chân, cúi đầu, há miệng.</summary>
    public struct TrickPose
    {
        /// <summary>Nâng người lên (mét, âm = hạ thấp).</summary>
        public float Lift;

        /// <summary>Ngả thân quanh trục ngang (độ, dương = chúi đầu xuống) / xoay quanh trục đứng / lăn quanh trục trước-sau.</summary>
        public float Pitch, Yaw, Roll;

        /// <summary>Điểm xoay nằm trước (+) / sau (−) giữa thân bấy nhiêu mét (ngồi: xoay quanh mông; cúi chào: quanh chân trước).</summary>
        public float PivotZ;

        /// <summary>Gập chân trước / chân sau (độ).</summary>
        public float FrontFold, BackFold;

        /// <summary>Cúi (+) / ngẩng (−) đầu thêm (độ).</summary>
        public float HeadPitch;

        /// <summary>Co (−) / giãn (+) theo chiều đứng.</summary>
        public float Squash;

        /// <summary>Há miệng 0..1.</summary>
        public float Mouth;
    }

    /// <summary>
    /// Đường cong hoạt cảnh 6 trò (dùng chung cho model Gen 1 và thú tạm, chỉ hình — luật dạy trò ở TrickService):
    /// Ngồi · Xoay vòng · Nhảy cao · Lăn tròn · Cúi chào · Nhảy múa.
    /// </summary>
    public static class TrickMotion
    {
        /// <summary>Tâm thân cao bấy nhiêu mét (xoay / lăn quanh đây cho khỏi chìm xuống đất).</summary>
        public const float BodyCenter = 0.26f;

        public static float Seconds(TrickKind kind)
        {
            switch (kind)
            {
                case TrickKind.Sit: return 1.7f;
                case TrickKind.Spin: return 1.1f;
                case TrickKind.Jump: return 1.05f;
                case TrickKind.Roll: return 1.5f;
                case TrickKind.Bow: return 1.5f;
                default: return 2.4f;
            }
        }

        /// <summary>Tư thế ở thời điểm t (0..1) của trò.</summary>
        public static TrickPose At(TrickKind kind, float t)
        {
            t = Mathf.Clamp01(t);
            var p = new TrickPose();
            float hold = Hold(t, 0.22f, 0.82f);
            switch (kind)
            {
                case TrickKind.Sit:   // hạ mông, ngẩng đầu, ngồi ngoan rồi đứng dậy
                    p.PivotZ = -0.16f;
                    p.Pitch = -22f * hold;
                    p.BackFold = 62f * hold;
                    p.Lift = -0.05f * hold;
                    p.HeadPitch = -12f * hold;
                    break;
                case TrickKind.Spin:   // nhún lên rồi xoay tròn 1 vòng
                    p.Yaw = 360f * Smooth(Mathf.Clamp01((t - 0.08f) / 0.84f));
                    p.Lift = 0.1f * Mathf.Sin(t * Mathf.PI);
                    p.Squash = 0.04f * Mathf.Sin(t * Mathf.PI * 2f);
                    break;
                case TrickKind.Jump:   // khom người lấy đà, bật cao, há miệng, tiếp đất nhún
                    if (t < 0.25f)
                    {
                        float c = Mathf.Sin(t / 0.25f * Mathf.PI * 0.5f);
                        p.Squash = -0.14f * c;
                        p.Lift = -0.03f * c;
                        p.FrontFold = p.BackFold = 20f * c;
                    }
                    else if (t < 0.78f)
                    {
                        float a = (t - 0.25f) / 0.53f;
                        p.Lift = 0.75f * 4f * a * (1f - a);
                        p.Squash = 0.1f * Mathf.Sin(a * Mathf.PI);
                        p.Pitch = -12f * Mathf.Sin(a * Mathf.PI);
                        p.Mouth = Mathf.Sin(a * Mathf.PI);
                        p.FrontFold = -18f * Mathf.Sin(a * Mathf.PI);
                    }
                    else
                    {
                        float l = 1f - (t - 0.78f) / 0.22f;
                        p.Squash = -0.1f * Mathf.Sin(l * Mathf.PI);
                    }
                    break;
                case TrickKind.Roll:   // nằm xuống, lăn 1 vòng quanh trục trước-sau, đứng dậy
                    p.Lift = -0.06f * hold;
                    p.Roll = 360f * Smooth(Mathf.Clamp01((t - 0.15f) / 0.7f));
                    p.FrontFold = p.BackFold = 35f * hold;
                    break;
                case TrickKind.Bow:   // khuỵu chân trước, chúi đầu chào, ngẩng lên
                    p.PivotZ = 0.16f;
                    p.Pitch = 20f * hold;
                    p.FrontFold = 48f * hold;
                    p.HeadPitch = 28f * hold;
                    break;
                default:   // Nhảy múa: lắc lư sang 2 bên, nhún nhảy, quay qua quay lại
                    float beat = t * 6f;
                    float env = Hold(t, 0.08f, 0.92f);
                    p.Roll = 14f * Mathf.Sin(beat * Mathf.PI) * env;
                    p.Yaw = 28f * Mathf.Sin(beat * Mathf.PI * 0.5f) * env;
                    p.Lift = 0.09f * Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * env;
                    p.Mouth = 0.6f * Mathf.Max(0f, Mathf.Sin(beat * Mathf.PI * 0.5f)) * env;
                    p.FrontFold = 22f * Mathf.Max(0f, Mathf.Sin(beat * Mathf.PI)) * env;
                    break;
            }
            return p;
        }

        /// <summary>Dời + xoay thân theo tư thế trò, xoay quanh tâm thân (không chìm xuống đất khi lăn / ngồi).</summary>
        public static void Apply(TrickPose p, ref Vector3 localPos, ref Quaternion localRot)
        {
            Quaternion q = Quaternion.Euler(p.Pitch, p.Yaw, p.Roll);
            var pivot = new Vector3(0f, BodyCenter, p.PivotZ);
            localPos += Vector3.up * p.Lift + (pivot - q * pivot);
            localRot = q * localRot;
        }

        private static float Hold(float t, float inEnd, float outStart) =>
            t < inEnd ? Smooth(t / inEnd) : t > outStart ? Smooth((1f - t) / (1f - outStart)) : 1f;

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
