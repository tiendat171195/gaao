using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Khổ người của 1 bé lúc NGỒI (26/12, Dat: "bé ngồi xích đu ko vừa, ngồi xuyên qua ghế"), đo từ da thật của đúng bé đó (giai đoạn, hệ, DNA, độ mập).
    /// Mét thế giới; gốc = chỗ đặt chân của avatar, +Z = trước mặt bé. Đuôi không tính (đuôi tự né vật cứng).
    /// </summary>
    public struct SitBox
    {
        /// <summary>Phần chạm mặt ghế: mông / gót sau tới mũi chân trước, và nửa bề ngang.</summary>
        public float FootBack, FootFront, FootHalf;

        /// <summary>Cả thân + chân (chưa tính đầu): lưng tới ngực, nửa bề ngang.</summary>
        public float BodyBack, BodyFront, BodyHalf;

        /// <summary>Cả đầu: mũi nhô ra trước bao xa, nửa bề ngang đầu, đỉnh đầu cao bao nhiêu.</summary>
        public float HeadFront, HeadHalf, Top;

        public float FootLength => FootFront - FootBack;
        public float FootMid => 0.5f * (FootFront + FootBack);

        /// <summary>Bề ngang lớn nhất của cả người (dây xích đu phải nằm ngoài mức này).</summary>
        public float Half => Math.Max(BodyHalf, HeadHalf);

        /// <summary>Bé chưa đo được (khối tạm): cỡ mèo trung bình.</summary>
        public static SitBox Default => new SitBox
        {
            FootBack = -0.28f, FootFront = 0.32f, FootHalf = 0.17f, BodyBack = -0.3f, BodyFront = 0.36f, BodyHalf = 0.22f, HeadFront = 0.45f, HeadHalf = 0.2f, Top = 0.9f,
        };

        public SitBox Scaled(float k) => new SitBox
        {
            FootBack = FootBack * k, FootFront = FootFront * k, FootHalf = FootHalf * k, BodyBack = BodyBack * k, BodyFront = BodyFront * k, BodyHalf = BodyHalf * k,
            HeadFront = HeadFront * k, HeadHalf = HeadHalf * k, Top = Top * k,
        };
    }

    /// <summary>Chỗ ngồi đã tính xong: bé quay `Turn` độ so với hướng mặt ghế, gốc avatar đặt lệch tâm ghế `Side` (phải) / `Ahead` (trước) mét.</summary>
    public struct SeatPose
    {
        public float Turn, Side, Ahead;
    }

    /// <summary>Xếp bé vào ghế / ván xích đu cho vừa, không xuyên lưng ghế, chân không thò ra ngoài (C# thuần, test được).</summary>
    public static class SeatFit
    {
        /// <summary>Lông chừa thêm tới lưng ghế, tới dây xích đu (m).</summary>
        public const float Fur = 0.03f, RopeGap = 0.1f;

        /// <summary>Ván xích đu dài hơn chỗ bé ngồi mỗi đầu bấy nhiêu (m).</summary>
        public const float PlankRim = 0.06f;

        /// <summary>
        /// Ghế có lưng tựa. `back` / `front` = mép sau dùng được (mặt trước lưng ghế) và mép trước của mặt ghế, tính từ tâm ghế theo hướng ghế quay mặt;
        /// `half` = nửa chiều dài ghế; `side` = +1 quay sang phải ghế, −1 sang trái. Bé nhỏ vừa thì ngồi quay mặt ra trước, dài hơn mặt ghế thì xoay dần
        /// cho tới nằm dọc theo ghế (mặt vẫn ngoái ra cảnh).
        /// </summary>
        public static SeatPose Bench(in SitBox b, float back, float front, float half, float side)
        {
            side = side < 0f ? -1f : 1f;
            float turn = 90f;
            for (float t = 0f; t < 90f; t += 5f)
            {
                Reach(b, t, out float feetBack, out float feetFront, out float bodyBack);
                if (Math.Max(feetBack, bodyBack + Fur) + feetFront > front - back) continue;
                turn = t;
                break;
            }
            Reach(b, turn, out float fb, out float ff, out float bb);
            float least = back + Math.Max(fb, bb + Fur), most = front - ff;   // gốc avatar phải nằm trong khoảng này
            float ahead = least <= most ? least + Math.Min(0.35f * (most - least), 0.05f) : least;   // chật quá thì ưu tiên không xuyên lưng ghế
            float r = turn * MathF.PI / 180f, slide = -MathF.Sin(r) * b.FootMid;   // dọc ghế: bàn chân cân giữa ghế, 2 đầu không thò ra
            float room = Math.Max(0f, half - 0.5f * (b.FootLength * MathF.Sin(r) + 2f * b.FootHalf * MathF.Cos(r)));
            return new SeatPose { Turn = side * turn, Side = side * Clamp(slide, -room - Math.Abs(b.FootMid), room + Math.Abs(b.FootMid)), Ahead = ahead };
        }

        /// <summary>Nằm ngủ trên ghế (thu chân / cuộn tròn): bề ngang rộng hơn lúc ngồi, cũng phải lọt giữa lưng tựa và mép ghế.</summary>
        public static SitBox Lying(SitBox b)
        {
            b.BodyHalf = Math.Max(b.BodyHalf, 0.24f);
            return b;
        }

        /// <summary>Quay `t` độ thì chân lùi về sau / vươn ra trước, thân lùi về sau bao xa tính từ gốc avatar (m, đều ≥ 0 với dáng thường).</summary>
        private static void Reach(in SitBox b, float t, out float feetBack, out float feetFront, out float bodyBack)
        {
            float r = t * MathF.PI / 180f, c = MathF.Cos(r), s = MathF.Sin(r);
            feetBack = -b.FootBack * c + b.FootHalf * s;
            feetFront = b.FootFront * c + b.FootHalf * s;
            bodyBack = -b.BodyBack * c + Math.Max(b.BodyHalf, b.HeadHalf - 0.06f) * s;   // lưng ghế ngả ra sau: ngang tầm đầu thì lùi thêm vài cm
        }

        /// <summary>Xích đu vừa với bé: ván sâu bao nhiêu (m, theo hướng đu), dây cách giữa ván bao nhiêu, gốc avatar lùi khỏi tâm ván bao nhiêu.</summary>
        public static void Swing(in SitBox b, out float deep, out float half, out float ahead)
        {
            deep = Clamp(b.FootLength + 2f * PlankRim, 0.4f, 1.3f);
            half = Clamp(b.Half + RopeGap, 0.33f, 0.46f);
            ahead = -b.FootMid;
        }

        /// <summary>
        /// Bật nhảy lên / xuống chỗ ngồi cao `lift` m: lúc đi được `k` (0..1) quãng đường ngang thì chân ở độ cao bao nhiêu.
        /// Lên cao trước rồi mới sang ngang: chân qua hẳn mép ghế rồi hạ xuống, không chui xuyên mép.
        /// </summary>
        public static float Hop(float k, float lift)
        {
            k = Clamp01(k);
            return lift * Smooth(0f, 0.5f, k) + (0.16f + 0.3f * Math.Abs(lift)) * 4f * k * (1f - k);
        }

        /// <summary>Trước khi nhảy khỏi ghế, bé đứng dậy trong bấy nhiêu giây.</summary>
        public const float RiseTime = 0.24f;

        /// <summary>Đi được `k` quãng đường thì đã xoay được bao nhiêu phần từ hướng nhảy sang hướng ngồi: xoay xong trên không, trước khi đầu tới lưng ghế.</summary>
        public static float Swivel(float k) => Smooth(0f, 0.62f, k);

        /// <summary>Hộp bao của các điểm da đã đặt theo dáng (toạ độ avatar). `low` = thấp hơn mức này tính là chạm mặt ghế.</summary>
        internal static SitBox Of(IEnumerable<Vector3> body, IEnumerable<Vector3> head, float low)
        {
            const float Far = 9f;
            var b = new SitBox { FootBack = Far, FootFront = -Far, BodyBack = Far, BodyFront = -Far, HeadFront = -Far };
            foreach (Vector3 p in body)
            {
                b.BodyBack = Math.Min(b.BodyBack, p.Z);
                b.BodyFront = Math.Max(b.BodyFront, p.Z);
                b.BodyHalf = Math.Max(b.BodyHalf, Math.Abs(p.X));
                b.Top = Math.Max(b.Top, p.Y);
                if (p.Y > low) continue;
                b.FootBack = Math.Min(b.FootBack, p.Z);
                b.FootFront = Math.Max(b.FootFront, p.Z);
                b.FootHalf = Math.Max(b.FootHalf, Math.Abs(p.X));
            }
            foreach (Vector3 p in head)
            {
                b.HeadFront = Math.Max(b.HeadFront, p.Z);
                b.HeadHalf = Math.Max(b.HeadHalf, Math.Abs(p.X));
                b.Top = Math.Max(b.Top, p.Y);
            }
            return b.FootFront > b.FootBack && b.BodyFront > b.BodyBack && b.HeadFront > -Far ? b : SitBox.Default;
        }
    }
}
