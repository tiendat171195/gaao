using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;

namespace PawAI.Garden
{
    public enum ParkAnim { Stand = 0, Walk = 1, Run = 2, Sit = 3, Lie = 4, Belly = 5, Air = 6, Crouch = 7 }

    /// <summary>Cử chỉ ngắn lúc chơi ở 1 chỗ (màn hình diễn + phát tiếng).</summary>
    public enum ParkBeat
    {
        Bat = 0, Drink = 1, Shake = 2, Dig = 3, Sniff = 4, Roll = 5, Bounce = 6, Spin = 7, Look = 8, Whoosh = 9, Hop = 10, Call = 11, Scratch = 12, Yawn = 13, Purr = 14, Splash = 15, Flip = 16,
    }

    /// <summary>Bé đang ở đâu, cao bao nhiêu, nhìn hướng nào, dáng gì tại 1 thời điểm.</summary>
    public struct ParkPose
    {
        public Vector2 At, Face;
        public float Up;
        public ParkAnim Anim;
    }

    /// <summary>
    /// Bé làm gì ở từng chỗ chơi (G108): mỗi chỗ là 1 vòng lặp theo thời gian, chỉ phụ thuộc chỗ + ghế + giây, nên không phải gửi gì qua mạng mà máy nào cũng thấy giống nhau.
    /// </summary>
    public static class ParkSpots
    {
        private const float Deg = (float)Math.PI / 180f;

        private static Vector2 Dir(float deg) => new Vector2((float)Math.Cos(deg * Deg), (float)Math.Sin(deg * Deg));
        private static Vector2 Center(int spot) => ParkPlan.Spots[spot];
        private static float Mix(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
        private static float Ease(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return t * t * (3f - 2f * t);
        }

        /// <summary>1 vòng chơi dài mấy giây.</summary>
        public static float Period(int spot)
        {
            switch ((ParkSpotKind)spot)
            {
                case ParkSpotKind.Fountain: return 7f;
                case ParkSpotKind.Sand: return 6.4f;
                case ParkSpotKind.Trampoline: return BounceTime * 6f;
                case ParkSpotKind.Slide: return 8.6f;
                case ParkSpotKind.Pond: return 9f;
                case ParkSpotKind.Scratch: return 5.2f;
                case ParkSpotKind.Picnic: return 12f;
                default: return 5f;
            }
        }

        private const float BounceTime = 0.95f;

        private static readonly (float, ParkBeat)[][] Scores =
        {
            new[] { (0.8f, ParkBeat.Bat), (1.5f, ParkBeat.Bat), (1.55f, ParkBeat.Splash), (3.2f, ParkBeat.Drink), (3.8f, ParkBeat.Drink), (4.4f, ParkBeat.Drink), (5.8f, ParkBeat.Shake) },
            new[] { (0.3f, ParkBeat.Dig), (0.7f, ParkBeat.Dig), (1.1f, ParkBeat.Dig), (1.5f, ParkBeat.Dig), (1.9f, ParkBeat.Dig), (2.3f, ParkBeat.Dig), (3.1f, ParkBeat.Sniff), (4.1f, ParkBeat.Roll) },
            new[] { (0f, ParkBeat.Bounce), (BounceTime, ParkBeat.Bounce), (BounceTime * 2, ParkBeat.Bounce), (BounceTime * 3, ParkBeat.Bounce), (BounceTime * 3 + 0.08f, ParkBeat.Spin),
                    (BounceTime * 4, ParkBeat.Bounce), (BounceTime * 5, ParkBeat.Bounce), (BounceTime * 5 + 0.08f, ParkBeat.Flip) },
            new[] { (2.2f, ParkBeat.Look), (3.3f, ParkBeat.Whoosh), (4.3f, ParkBeat.Hop) },
            new[] { (0.9f, ParkBeat.Drink), (1.5f, ParkBeat.Drink), (2.1f, ParkBeat.Drink), (4f, ParkBeat.Bat), (4.1f, ParkBeat.Splash), (6.4f, ParkBeat.Call) },
            new[] { (0.4f, ParkBeat.Scratch), (0.8f, ParkBeat.Scratch), (1.2f, ParkBeat.Scratch), (1.6f, ParkBeat.Scratch), (2f, ParkBeat.Scratch), (2.4f, ParkBeat.Scratch), (3.6f, ParkBeat.Yawn) },
            new[] { (2.5f, ParkBeat.Purr), (6f, ParkBeat.Purr), (10.4f, ParkBeat.Yawn) },
            new[] { (0.9f, ParkBeat.Bat), (1.7f, ParkBeat.Hop), (3f, ParkBeat.Bat), (3.9f, ParkBeat.Hop) },
        };

        /// <summary>Mỗi ghế lệch nhịp nhau để các bé không làm y hệt cùng lúc (cầu trượt: bé này trượt thì bé kia đang vòng lại thang).</summary>
        private static float Shift(int spot, int seat) =>
            (ParkSpotKind)spot == ParkSpotKind.Trampoline ? seat * BounceTime * 0.5f : Period(spot) * seat / ParkPlan.SpotSeats[spot];

        /// <summary>Các cử chỉ rơi vào khoảng (from, to] giây.</summary>
        public static void Beats(int spot, int seat, float from, float to, List<ParkBeat> into)
        {
            float p = Period(spot), shift = Shift(spot, seat);
            foreach ((float, ParkBeat) b in Scores[spot])
            {
                float a = (from + shift - b.Item1) / p, c = (to + shift - b.Item1) / p;
                if (Math.Floor(c) > Math.Floor(a) && to + shift >= b.Item1) into.Add(b.Item2);
            }
        }

        /// <summary>Chỗ trên đất bé phải tới trước khi vào chơi.</summary>
        public static Vector2 Entry(int spot, int seat)
        {
            switch ((ParkSpotKind)spot)
            {
                case ParkSpotKind.Trampoline: return Center(spot) + new Vector2(seat == 0 ? -1.3f : 0.2f, seat == 0 ? 1.5f : 2f);
                case ParkSpotKind.Slide: return Center(spot) + new Vector2(ParkMap.LadderX - 0.75f, seat * 0.7f);
                default: return At(spot, seat, 0f).At;
            }
        }

        public static ParkPose At(int spot, int seat, float t)
        {
            float p = Period(spot), k = (t + Shift(spot, seat)) % p;
            Vector2 c = Center(spot);
            switch ((ParkSpotKind)spot)
            {
                case ParkSpotKind.Fountain:
                    {
                        Vector2 d = Dir(new[] { 215f, 325f, 20f, 155f }[seat]);
                        return new ParkPose { At = c + d * (ParkMap.FountainRadius + 0.42f), Face = c, Anim = ParkAnim.Stand };
                    }
                case ParkSpotKind.Sand:
                    {
                        Vector2 d = Dir(100f + 120f * seat);
                        return new ParkPose { At = c + d * 0.95f, Face = c + Dir(145f + 120f * seat) * 1.6f, Anim = k > 2.7f && k < 3.8f ? ParkAnim.Crouch : ParkAnim.Stand };
                    }
                case ParkSpotKind.Trampoline:
                    {
                        float b = k / BounceTime, f = b - (float)Math.Floor(b), high = Mix(0.35f, 0.95f, t / 6f) * ((int)b == 3 || (int)b == 5 ? 1.15f : 0.9f);
                        return new ParkPose
                        {
                            At = c + new Vector2(seat == 0 ? -0.55f : 0.55f, 0f), Face = c + new Vector2(seat == 0 ? 3f : -3f, -2.5f), Up = ParkMap.TrampolineTop + high * 4f * f * (1f - f),
                            Anim = ParkAnim.Air,
                        };
                    }
                case ParkSpotKind.Slide: return Slide(c, k);
                case ParkSpotKind.Pond:
                    {
                        float a = new[] { 180f, 207f, 153f }[seat];
                        return new ParkPose { At = c + Dir(a) * (ParkMap.PondRadius + 0.36f), Face = c, Anim = k > 2.8f && k < 3.9f ? ParkAnim.Crouch : k > 5.2f ? ParkAnim.Sit : ParkAnim.Stand };
                    }
                case ParkSpotKind.Scratch:
                    {
                        Vector2 post = ParkMap.ScratchPost(seat);
                        return new ParkPose { At = post + new Vector2(0f, -0.5f), Face = post + new Vector2(0f, 0.5f), Anim = ParkAnim.Stand };
                    }
                case ParkSpotKind.Picnic:
                    return new ParkPose { At = c + new Vector2((seat - 1) * 0.72f, seat == 1 ? 0.1f : -0.12f), Face = c + new Vector2((seat - 1) * 1.1f, -4f), Up = 0.03f, Anim = k > 6.5f && k < 10f ? ParkAnim.Belly : ParkAnim.Lie };
                default:
                    {
                        float swing = 26f * (Ease((k - 1.9f) / 0.9f) - Ease((k - 4.1f) / 0.9f)), a = 210f + 105f * seat + swing;
                        bool step = (k > 1.9f && k < 2.8f) || k > 4.1f;
                        return new ParkPose { At = c + Dir(a) * 1.35f, Face = c + Dir(a) * 3f + new Vector2(0f, -1.2f), Anim = step ? ParkAnim.Walk : ParkAnim.Stand };
                    }
            }
        }

        /// <summary>Leo thang, ngồi trên sàn ngó xuống, tuột xuống máng, chạy vòng bên hông về chân thang.</summary>
        private static ParkPose Slide(Vector2 c, float k)
        {
            const float climb = 1.9f, look = 3.3f, down = 4.3f, off = 5.1f, all = 8.6f;
            var o = new ParkPose { Anim = ParkAnim.Walk };
            float x, y = 0f, z = 0f;
            var ahead = new Vector2(1f, 0f);
            if (k < climb)
            {
                float u = k / climb;
                x = Mix(ParkMap.LadderX - 0.35f, ParkMap.DeckFrom + 0.15f, u);
                y = ParkMap.SlideTop * Ease(u);
            }
            else if (k < look)
            {
                x = Mix(ParkMap.DeckFrom + 0.15f, ParkMap.DeckTo - 0.08f, (k - climb) / 0.5f);
                y = ParkMap.SlideTop;
                o.Anim = k > climb + 0.5f ? ParkAnim.Sit : ParkAnim.Walk;
            }
            else if (k < down)
            {
                float u = (k - look) / (down - look), s = u * u * (1.6f - 0.6f * u);
                x = Mix(ParkMap.DeckTo - 0.08f, ParkMap.ChuteEnd, s);
                y = ChuteHeight(x);
                o.Anim = ParkAnim.Sit;
            }
            else if (k < off)
            {
                x = Mix(ParkMap.ChuteEnd, ParkMap.ChuteEnd + 0.6f, Ease((k - down) / 0.5f));
                y = 0.14f * Math.Max(0f, 1f - (k - down) / 0.3f);
                o.Anim = ParkAnim.Stand;
            }
            else
            {
                float u = (k - off) / (all - off);   // nửa vòng bầu dục bên hông phía nam
                float a = u * (float)Math.PI;
                x = Mix(ParkMap.ChuteEnd + 0.6f, ParkMap.LadderX - 0.35f, 0.5f - 0.5f * (float)Math.Cos(a));
                z = -1.15f * (float)Math.Pow(Math.Sin(a), 0.7);
                ahead = new Vector2(-(float)Math.Sin(a) - 0.05f, -(float)Math.Cos(a) * 0.8f);
                o.Anim = ParkAnim.Run;
            }
            o.At = c + new Vector2(x, z);
            o.Up = y;
            o.Face = o.At + ahead * 2f;
            return o;
        }

        /// <summary>Độ cao mặt máng trượt ở `x` (tính từ tâm cầu trượt): dốc đều, cuối máng hớt lên nằm ngang.</summary>
        public static float ChuteHeight(float x)
        {
            float u = Math.Max(0f, Math.Min(1f, (x - ParkMap.DeckTo) / (ParkMap.ChuteEnd - ParkMap.DeckTo)));
            return Mix(ParkMap.SlideTop, 0.14f, u < 0.82f ? u / 0.9f : Mix(0.911f, 1f, (u - 0.82f) / 0.18f));
        }
    }
}
