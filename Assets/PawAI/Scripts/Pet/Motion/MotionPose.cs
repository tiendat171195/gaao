using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Kênh tư thế của thân da liền trong 1 frame (Phase 20.4): mỗi việc (bước đi, đòn, thủ, tập tính, ăn, ngủ, trò...) cộng dồn vào đây,
    /// rồi bộ dựng của từng họ loài (mèo / hổ, chim, rắn, rồng) đổi ra góc xương + IK chân. Góc = độ, khoảng cách = mét theo cỡ gốc của model.
    /// Kênh theo nghĩa (ngồi, nằm, rình, chồm...) thay cho góc chân trần trụi của hoạt cảnh Phase 19 để mỗi loài tự hiểu theo bộ xương của mình.
    /// </summary>
    public struct MotionPose
    {
        // ---------------------------------------------------------------- đầu / cổ
        /// <summary>Cúi (+) / ngẩng (−), quay phải (+), nghiêng (+ = sang trái) — so với hướng "đứng thẳng" đã ổn định theo loài.</summary>
        public float HeadPitch, HeadYaw, HeadRoll;

        /// <summary>Há miệng (độ).</summary>
        public float Jaw;

        /// <summary>Vươn cổ ra trước (+) / rụt cổ (−), −1..1.</summary>
        public float NeckReach;

        /// <summary>Ngẩng cao cổ (+) / hạ thấp cổ (−), −1..1 (rắn ngẩng như hổ mang, rồng vươn cổ).</summary>
        public float NeckRaise;

        /// <summary>Tai cụp ra sau 0..1.</summary>
        public float EarBack;

        // ---------------------------------------------------------------- thân
        /// <summary>Ngả cả thân quanh hông: chúi (+) / ngửa (−); nghiêng; xoay ngang.</summary>
        public float BodyPitch, BodyRoll, BodyYaw;

        /// <summary>0..1: hạ thấp người (gập chân, rình mồi / thủ thế).</summary>
        public float Crouch;

        /// <summary>0..1: chồm lên 2 chân sau (cào, gầm, đập xuống).</summary>
        public float Rear;

        /// <summary>−1..1: cong lưng lên (+, mèo xù dọa / co mình) / võng lưng (−, vươn vai).</summary>
        public float Arch;

        /// <summary>0..1 ngồi, 0..1 nằm (bụng chạm đất).</summary>
        public float Sit, Lie;

        /// <summary>Lăn ra đất (độ quanh trục trước-sau của cả thân, chân hướng lên trời).</summary>
        public float RollSide;

        /// <summary>Lắc mông trước khi vồ (độ xoay ngang của hông).</summary>
        public float Wiggle;

        /// <summary>Cong cột sống thành chữ C (độ; + = đầu và đuôi cùng vòng về bên trái) — đuổi đuôi, ngoái nhìn đuôi.</summary>
        public float Bend;

        /// <summary>0..1: nằm ngửa phơi bụng (lăn hẳn lưng xuống đất, 4 chân co lên) — model cứng cũng lăn được qua kênh này.</summary>
        public float Belly;

        /// <summary>Vặn mình (độ): ngực lăn trước hông bấy nhiêu, lúc lăn qua lăn lại dưới đất.</summary>
        public float Twist;

        /// <summary>0..1: đang ngửa, 4 chân buông lỏng (khuỷu, gối gập, cổ chân cụp xuống) thay cho co cứng như lúc nhảy.</summary>
        public float Limp;

        /// <summary>Hạ / nâng cả thân thêm (m) — chân vẫn bám đất.</summary>
        public float Drop;

        // ---------------------------------------------------------------- chân (thú 4 chân: FL, FR, BL, BR; chim dùng BL = chân trái, BR = chân phải)
        /// <summary>Dời bàn chân (m): chân đang bám đất = dời trên mặt đất; chân đã nhấc (Lift) = dời theo thân so với chỗ nghỉ.</summary>
        public Vector3 PawFL, PawFR, PawBL, PawBR;

        /// <summary>0..1: nhấc chân khỏi đất (cào, giơ chân liếm, vồ).</summary>
        public float LiftFL, LiftFR, LiftBL, LiftBR;

        /// <summary>0..1: co hết chân sát thân (đang nhảy / đang bay).</summary>
        public float Tuck;

        /// <summary>0..1: duỗi 2 chân trước ra trước, 2 chân sau ra sau (đang vồ giữa không trung).</summary>
        public float Reach;

        /// <summary>Dời cả thân so với 4 bàn chân đang bám đất (m): dồn người tới khi cào, lùi lấy đà.</summary>
        public Vector3 Shift;

        /// <summary>
        /// Vươn chân trước tới 1 điểm tính từ KHỚP VAI (m, trục thân: X phải, Y lên, Z trước) với độ mạnh 0..1 — đường móng khi cào, bám mép ghế.
        /// PawTurn = hướng bàn chân (độ: cúi, quay ngang, nghiêng).
        /// </summary>
        public Vector3 AimFL, AimFR, PawTurnFL, PawTurnFR;
        public float AimFLk, AimFRk;

        // ---------------------------------------------------------------- nằm (đi kèm Lie; cả 3 = 0: nằm nhân sư, 2 chân trước duỗi)
        /// <summary>0..1 nằm gập chân dưới ngực (ổ bánh mì).</summary>
        public float Loaf;

        /// <summary>−1..1 cuộn tròn người ngủ (dấu = cuộn về bên trái − / phải +).</summary>
        public float Curl;

        /// <summary>−1..1 nằm nghiêng duỗi 4 chân (dấu = lưng quay về bên trái − / phải +).</summary>
        public float Side;

        /// <summary>0..1: gục đầu tới khi cằm tựa lên mặt đất / lên 2 chân trước (ngủ).</summary>
        public float Chin;

        // ---------------------------------------------------------------- cánh
        /// <summary>0..1 xòe cánh; vỗ (độ, + = cánh lên); khép ra trước ngực (độ); quét cánh về trước (0..1); khép sát thân (0..1).</summary>
        public float Wing, Flap, WingFwd, WingSweep, WingFold;

        // ---------------------------------------------------------------- đuôi
        /// <summary>Vẫy (độ biên độ thêm), nhấc (độ), vung ngang (độ), quấn quanh người 0..1.</summary>
        public float TailWag, TailLift, TailSwing, TailCurl;

        // ---------------------------------------------------------------- rắn
        /// <summary>0..1 cuộn tròn; đung đưa ngang (độ); 0..1 duỗi thẳng thân (phơi nắng / phóng tới).</summary>
        public float Coil, Sway, Straight;

        // ---------------------------------------------------------------- cả thân
        /// <summary>Nhấc cả thân khỏi đất (m, cỡ gốc) — nhảy vồ / bật lên.</summary>
        public float Leap;

        /// <summary>Xoay cả thân quanh trục đứng (độ).</summary>
        public float Spin;

        /// <summary>Co (−) / giãn (+) theo chiều đứng.</summary>
        public float Squash;

        // ---------------------------------------------------------------- hiệu ứng
        /// <summary>0..1 mắt lóe sáng (nhìn hóa đá / mắt thần).</summary>
        public float Glare;

        /// <summary>0..1 xù lông (chim xù khi ngủ / thủ, mèo xù dọa).</summary>
        public float Puff;
    }
}
