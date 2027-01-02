using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Core
{
    /// <summary>
    /// Nơi các bé của nhiều người gặp nhau: công viên (<see cref="ParkPlan"/>) hoặc vườn nhà 1 người (<see cref="YardPlan"/>, G116). Máy chủ, máy người chơi, bé hàng xóm
    /// cùng đọc 1 bảng này, nên phòng nào cũng chạy bằng cùng 1 bộ luật.
    /// </summary>
    public abstract class MeetPlace
    {
        public static readonly MeetPlace Park = new ParkPlace(), Yard = new YardPlace();

        public abstract int Seats { get; }
        public abstract Vector2 Gate { get; }

        /// <summary>Bãi trống cho từng cặp chơi với nhau.</summary>
        public abstract Vector2[] Grounds { get; }

        /// <summary>Chỗ thong thả đi dạo / chỗ chơi có sẵn (rỗng = không có).</summary>
        public abstract Vector2[] Strolls { get; }
        public abstract Vector2[] Spots { get; }

        public abstract Vector2 Clamp(float x, float z);
        public abstract bool IsPlay(int act);

        /// <summary>Trò có thắng thua, mỗi lúc chỉ 1 trận trong cả nơi này.</summary>
        public virtual bool IsMatch(int act) => false;

        /// <summary>Trò `act` chơi ở bãi nào (-1 = kín chỗ). `busy` = các bãi đang có cặp chơi, `crowd` = đang có mấy bé.</summary>
        public virtual int Ground(int act, Vector2 at, ICollection<int> busy, int crowd)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < Grounds.Length; i++)
            {
                float d = Vector2.DistanceSquared(at, Grounds[i]);
                if (d >= near || (busy != null && busy.Contains(i))) continue;
                near = d;
                best = i;
            }
            return best;
        }

        public virtual double PlaySeconds(int act) => ParkPlan.PlaySeconds;
        public virtual double IdleSeconds => ParkPlan.IdleSeconds;
        public virtual double AskAgainSeconds => ParkPlan.AskAgainSeconds;
        public virtual int MaxRefusals => ParkPlan.MaxRefusals;

        /// <summary>Bé hàng xóm nghỉ bao lâu giữa 2 lần rủ bé khác chơi.</summary>
        public virtual double AskRest => 70.0;

        private sealed class ParkPlace : MeetPlace
        {
            public override int Seats => ParkPlan.Seats;
            public override Vector2 Gate => ParkPlan.Gate;
            public override Vector2[] Grounds => ParkPlan.Grounds;
            public override Vector2[] Strolls => ParkPlan.Strolls;
            public override Vector2[] Spots => ParkPlan.Spots;
            public override Vector2 Clamp(float x, float z) => ParkPlan.Clamp(x, z);
            public override bool IsPlay(int act) => ParkPlan.IsPlay(act);
        }

        private sealed class YardPlace : MeetPlace
        {
            public override int Seats => YardPlan.Seats;
            public override Vector2 Gate => YardPlan.Gate;
            public override Vector2[] Grounds => YardPlan.Grounds;
            public override Vector2[] Strolls => YardPlan.Strolls;
            public override Vector2[] Spots => Array.Empty<Vector2>();
            public override Vector2 Clamp(float x, float z) => YardPlan.Clamp(x, z);
            public override bool IsPlay(int act) => YardPlan.IsPlay(act);
            public override bool IsMatch(int act) => YardPlan.IsMatch(act);
            public override int Ground(int act, Vector2 at, ICollection<int> busy, int crowd) => YardPlan.Ground(act, at, busy, crowd);
            public override double PlaySeconds(int act) => act == YardPlan.Board ? YardPlan.BoardSeconds : base.PlaySeconds(act);
            public override double AskAgainSeconds => 8.0;
            public override int MaxRefusals => int.MaxValue;   // vườn nhà bạn: bé bận thì lát nữa rủ lại, không giận luôn
            public override double AskRest => 20.0;
        }
    }

    /// <summary>
    /// Vườn nhà lúc có khách (G116). Toạ độ là toạ độ của vườn (x = phải, y = z của cảnh). Mỗi lúc chỉ 1 trận (<see cref="IsMatch"/>) ở bãi lớn trước nhà;
    /// trò hiền (liếm lông, nằm cạnh, nhảy nhót, hát đối) thì cặp khác vẫn chơi được ở 2 bãi nhỏ.
    /// </summary>
    public static class YardPlan
    {
        /// <summary>Tối đa bấy nhiêu khách cùng lúc, cộng bé chủ nhà.</summary>
        public const int Guests = 4, Seats = Guests + 1;

        /// <summary>Số của MeetAct (có test giữ khớp).</summary>
        public const int Greet = 0, Chase = 1, Spar = 2, Board = 8;

        /// <summary>1 buổi cờ ca-rô dài nhất (giây): tới 3 ván, mỗi nước bé nghĩ một lát.</summary>
        public const double BoardSeconds = 420;

        /// <summary>Lời xin qua chơi chưa vào được phòng thì máy chờ bấy nhiêu giây rồi báo.</summary>
        public const float EnterSeconds = 7f;

        /// <summary>Ngay trong cổng vườn.</summary>
        public static readonly Vector2 Gate = new Vector2(9.3f, -10.45f);

        /// <summary>0 = bãi lớn (PlayDate.Field), còn lại là bãi nhỏ.</summary>
        public static readonly Vector2[] Grounds = { new Vector2(-0.2f, -4.6f), new Vector2(2.9f, -9.3f), new Vector2(-2.3f, -9.3f) };

        /// <summary>Bãi nhỏ cần trống bấy nhiêu quanh tâm.</summary>
        public const float QuietRadius = 1.6f;

        public static readonly Vector2[] Strolls =
        {
            new Vector2(5.4f, -8.2f), new Vector2(3.9f, -4.4f), new Vector2(-4.4f, -4.2f), new Vector2(0.3f, -7.9f), new Vector2(-4.6f, -7f), new Vector2(5.2f, -10.9f), new Vector2(0.4f, -11.2f), new Vector2(3.4f, -7f),
        };

        /// <summary>Bé không chơi thì đứng ngoài khoảng này mà xem (tính từ tâm bãi).</summary>
        public static float KeepOff(int ground) => ground == 0 ? 2.9f : QuietRadius + 0.2f;

        /// <summary>Bé rảnh đang đứng trên bãi có cặp đang chơi: lùi ra mép bãi, vẫn về phía mình đang đứng. null = chỗ này không vướng ai.</summary>
        public static Vector2? StepAside(Vector2 at, ICollection<int> busy)
        {
            bool On(Vector2 p, out int ground)
            {
                ground = -1;
                foreach (int g in busy)
                    if (g >= 0 && g < Grounds.Length && Vector2.Distance(p, Grounds[g]) < KeepOff(g)) ground = g;
                return ground >= 0;
            }
            if (busy == null || busy.Count == 0 || !On(at, out int here)) return null;
            Vector2 off = at - Grounds[here];
            double a = off.LengthSquared() > 0.01f ? Math.Atan2(off.Y, off.X) : 0.4;
            for (int i = 0; i < 9; i++)
            {
                double b = a + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 0.7;
                Vector2 to = Grounds[here] + new Vector2((float)Math.Cos(b), (float)Math.Sin(b)) * (KeepOff(here) + 0.45f);
                if (Vector2.Distance(to, Clamp(to.X, to.Y)) < 0.01f && !On(to, out _)) return to;
            }
            return null;
        }

        private static readonly Vector2 Min = new Vector2(-9.3f, -12.3f), Max = new Vector2(9.3f, 13.2f);

        public static bool IsPlay(int act) => act >= Greet && act <= 6 || act == Board;

        public static bool IsMatch(int act) => act == Chase || act == Spar || act == Board;

        public static Vector2 Clamp(float x, float z)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z)) return Gate;
            return new Vector2(Math.Max(Min.X, Math.Min(Max.X, x)), Math.Max(Min.Y, Math.Min(Max.Y, z)));
        }

        /// <summary>Trận thì phải ở bãi lớn. Trò hiền: chỉ có 2 bé trong vườn thì cũng ở bãi lớn cho rộng, đông hơn thì nhường bãi lớn cho trận.</summary>
        public static int Ground(int act, Vector2 at, ICollection<int> busy, int crowd)
        {
            bool Free(int i) => busy == null || !busy.Contains(i);
            if (IsMatch(act) || crowd <= 2) return Free(0) ? 0 : -1;
            int a = Vector2.DistanceSquared(at, Grounds[1]) <= Vector2.DistanceSquared(at, Grounds[2]) ? 1 : 2;
            return Free(a) ? a : Free(3 - a) ? 3 - a : Free(0) ? 0 : -1;
        }
    }

    /// <summary>
    /// Luật xin qua chơi lúc cổng đóng (G116), máy chủ và máy dùng chung. Dat 2/1: "Mỗi lần request hiệu lực 15p, nếu dc approve mà vào sau thời gian đó thì invite mất hiệu lực".
    /// </summary>
    public static class VisitRules
    {
        /// <summary>1 lời xin có hiệu lực bấy nhiêu phút, tính từ lúc GỬI (được duyệt không tính lại từ đầu). Muốn đổi mốc tính thì chỉ sửa <see cref="EndsMs"/>.</summary>
        public const int Minutes = 15;

        /// <summary>Bị từ chối thì bấy nhiêu phút sau mới xin lại được.</summary>
        public const int AgainMinutes = 5;

        /// <summary>1 người đang chờ nhiều nhất bấy nhiêu nhà trả lời; 1 nhà nhận nhiều nhất bấy nhiêu lời xin đang chờ.</summary>
        public const int MaxSent = 5, MaxWaiting = 20;

        /// <summary>Lúc nào hết hiệu lực (ms UTC theo đồng hồ của nơi giữ lời xin).</summary>
        public static long EndsMs(long askedMs, long answeredMs) => askedMs + Minutes * 60000L;
    }

    /// <summary>Lời xin qua chơi đang ở đâu.</summary>
    public enum VisitAskState { None = 0, Waiting = 1, Yes = 2, No = 3 }
}
