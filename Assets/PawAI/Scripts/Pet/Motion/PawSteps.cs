using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// 4 bàn chân bám đất THẬT (24/12): bàn chân đã đặt xuống thì đứng yên một chỗ trong thế giới, thân đi / xoay / nhún qua bên trên nó;
    /// tới nhịp mới nhấc lên, vẽ vòng cung sang chỗ đặt kế tiếp đoán theo đà đi + đà xoay. Đứng tại chỗ mà thân xoay hay bị đẩy lệch thì
    /// tự bước nhỏ từng chân (chéo nhau) cho tới khi về đúng tư thế: xoay người thấy rõ từng bước, không trượt như búp bê trên đĩa.
    /// Đơn vị mét thế giới. C# thuần.
    /// </summary>
    public sealed class PawSteps
    {
        private struct Paw
        {
            public Vector3 At, From;   // chỗ đang đặt / chỗ vừa nhấc lên
            public float Yaw, FromYaw; // hướng bàn chân (độ, thế giới)
            public float W, W0;        // −1 đang đặt; 0..1 đang nhấc; W0 = nhịp lúc bắt đầu nhấc
            public bool Ready, Own;    // Own = bước nhỏ tại chỗ (không theo nhịp đi)
            public Vector3 Fix, Shown; // độ lệch còn lại sau khi đổi trạng thái (tan dần, bàn chân không nhảy cóc) / chỗ đã hiện khung trước
            public float FixYaw, ShownYaw, Rate;   // Rate = 1 / số giây của cả bước
            public int State;
        }

        /// <summary>Kết quả 1 chân: chỗ bàn chân (thế giới, y = độ cao nhấc), hướng, độ nhấc 0..1.</summary>
        public struct Out
        {
            public Vector3 At;
            public float Yaw, Swing;
        }

        private readonly Paw[] _p = new Paw[4];
        private readonly bool[] _was = new bool[4];
        public readonly Out[] Result = new Out[4];

        /// <summary>Chân nào vừa đặt xuống đất trong khung hình này (bit i = chân i).</summary>
        public int Planted { get; private set; }

        /// <summary>Số chân đang nhấc.</summary>
        public int Swinging
        {
            get
            {
                int n = 0;
                for (int i = 0; i < 4; i++)
                    if (_p[i].W >= 0f) n++;
                return n;
            }
        }

        public void Reset()
        {
            for (int i = 0; i < 4; i++) _p[i].Ready = false;
        }

        /// <summary>
        /// 1 khung hình. `home(i)` = chỗ đặt chân lúc đứng thẳng nếu thân ở `pos` hướng `yaw`; `go` = đang theo nhịp bước (chân i ở pha phase[i],
        /// `duty` = phần thời gian chạm đất, `hz` nhịp mỗi giây); `reach` = lệch tối đa khỏi chỗ đứng (m); `lift` = cao nhấc (m); `free` = chân không bám đất
        /// (đang nhảy, bay, nằm): đi theo thân, đặt lại từ đầu khi chạm đất; `settle` = tốc độ trôi êm khi đổi trạng thái (mỗi giây).
        /// </summary>
        public void Step(float dt, Vector3 pos, float yaw, Vector3 vel, float yawRate, Vector3[] home, float[] phase, bool go, float duty, float hz,
                         float reach, float lift, bool free, List<Solid> solids, float pawRadius, float settle = 26f)
        {
            hz = Math.Max(0.4f, hz);
            Planted = 0;
            for (int i = 0; i < 4; i++) _was[i] = _p[i].Ready;
            float stance = duty / hz, swing = (1f - duty) / hz;
            for (int i = 0; i < 4; i++)
            {
                ref Paw p = ref _p[i];
                Vector3 now = Place(home[i], pos, yaw);
                if (!p.Ready || free)
                {
                    p = new Paw { At = now, From = now, Yaw = yaw, FromYaw = yaw, W = -1f, Ready = true, Fix = p.Fix, Shown = p.Shown, FixYaw = p.FixYaw, ShownYaw = p.ShownYaw, State = p.State };
                    Result[i] = new Out { At = now, Yaw = yaw };
                    continue;
                }
                if (go)
                {
                    float f = phase[i];
                    if (p.Own && (f < duty || f - duty > 0.5f * (1f - duty) || p.W > 0.35f))   // vừa bắt đầu đi mà chân này còn dở bước nhỏ tại chỗ: bước nốt cho xong, đừng dập xuống
                    {
                        p.W += dt * p.Rate;
                        if (p.W >= 1f)
                        {
                            Planted |= 1 << i;
                            Land(ref p, home[i], pos, yaw, vel, yawRate, 0f, stance * Clamp01(1f - f / duty) * 0.5f, solids, pawRadius);
                        }
                    }
                    else if (f < duty)
                    {
                        if (p.W >= 0f)
                        {
                            Planted |= 1 << i;
                            Land(ref p, home[i], pos, yaw, vel, yawRate, 0f, stance * (1f - f / duty) * 0.5f, solids, pawRadius);
                        }
                    }
                    else
                    {
                        float w = (f - duty) / (1f - duty);
                        if (p.W < 0f && w < 0.6f) Raise(ref p, w);   // vào nhịp giữa chừng (vừa bắt đầu đi): cuối nhịp thì chờ nhịp sau
                        else if (p.Own)   // nhập nhịp đi: giữ nguyên đang bước được bao nhiêu
                        {
                            float u = Math.Min(0.9f, p.W);
                            w = Math.Min(w, 0.95f);
                            p.W0 = (w - u) / (1f - u);
                            p.W = w;
                            p.Own = false;
                        }
                        if (p.W >= 0f) p.W = Math.Max(p.W, w);
                        p.Rate = Math.Min(12f, 1f / swing);
                    }
                }
                else if (p.W >= 0f)
                {
                    p.Rate = Toward(p.Rate, 1f / StepSeconds, 9f * dt);   // vừa dừng: bước dở đi nốt theo nhịp cũ rồi mới nhanh lên
                    p.W += dt * p.Rate;
                    if (p.W >= 1f)
                    {
                        Planted |= 1 << i;
                        Land(ref p, home[i], pos, yaw, vel, yawRate, 0f, 0f, solids, pawRadius);
                    }
                }
                // không để chân bị kéo xa quá tầm với (bị đẩy / lướt đi): chân trượt theo
                Vector3 off = p.At - now;
                float l = new Vector2(off.X, off.Z).Length();
                if (p.W < 0f && l > reach) p.At = now + off * (reach / l);
                float twist = BodyTrack.Wrap(p.Yaw - yaw);
                if (p.W < 0f && Math.Abs(twist) > 75f) p.Yaw = yaw + 75f * Math.Sign(twist);   // thân xoay quá xa: bàn chân xoay theo
            }
            if (!go && !free) Settle(home, pos, yaw, yawRate, reach);

            for (int i = 0; i < 4 && !free; i++)
            {
                ref Paw p = ref _p[i];
                if (p.W < 0f)
                {
                    Result[i] = new Out { At = new Vector3(p.At.X, pos.Y, p.At.Z), Yaw = p.Yaw };
                    continue;
                }
                float u = Clamp01((p.W - p.W0) / Math.Max(0.05f, 1f - p.W0));
                float left = go && !p.Own ? (1f - p.W) * swing : (1f - p.W) / Math.Max(1f, p.Rate);
                Vector3 to = Target(home[i], pos, yaw, vel, yawRate, left, go ? stance * 0.5f : 0f, solids, pawRadius);
                float s = Smooth(u);
                Vector3 at = Vector3.Lerp(p.From, to, s);
                at.Y = pos.Y + lift * MathF.Sin(Pi * MathF.Pow(u, 0.85f)) * (go ? 1f : 0.75f);
                Result[i] = new Out { At = at, Yaw = p.FromYaw + BodyTrack.Wrap(yaw + yawRate * left - p.FromYaw) * s, Swing = Bell(u) };
            }
            // vừa đổi trạng thái (nhấc, đặt, dừng bước, rời đất): giữ chỗ đang hiện rồi trôi êm về chỗ mới trong ~0,1 giây
            float fade = MathF.Exp(-settle * dt);
            for (int i = 0; i < 4; i++)
            {
                ref Paw p = ref _p[i];
                int state = (free ? 4 : 0) + (go ? 2 : 0) + (p.W >= 0f ? 1 : 0);
                if (!_was[i])
                {
                    p.Fix = Vector3.Zero;
                    p.FixYaw = 0f;
                }
                else if (state != p.State)
                {
                    p.Fix = p.Shown + vel * (free ? dt : 0f) - Result[i].At;
                    p.FixYaw = BodyTrack.Wrap(p.ShownYaw - Result[i].Yaw);
                    if (p.Fix.LengthSquared() > 0.25f) p.Fix = Vector3.Zero;
                }
                p.State = state;
                p.Fix *= fade;
                p.FixYaw *= fade;
                Result[i].At += p.Fix;
                Result[i].Yaw += p.FixYaw;
                p.Shown = Result[i].At;
                p.ShownYaw = Result[i].Yaw;
            }
        }

        /// <summary>1 bước nhỏ khi đứng tại chỗ (giây).</summary>
        public float StepSeconds = 0.17f;

        private static readonly int[] Diagonal = { 3, 2, 1, 0 };   // FL–BR, FR–BL

        /// <summary>Đứng tại chỗ: chân nào lệch nhiều nhất thì nhấc bước về, mỗi lúc chỉ 1 cặp chân chéo nhau rời đất.</summary>
        private void Settle(Vector3[] home, Vector3 pos, float yaw, float yawRate, float reach)
        {
            int up = -1, n = 0;
            for (int i = 0; i < 4; i++)
                if (_p[i].W >= 0f)
                {
                    up = i;
                    n++;
                }
            if (n >= 2) return;
            bool turning = Math.Abs(yawRate) > 25f;
            float need = reach * (turning ? 0.2f : 0.14f), best = 0f;
            int pick = -1;
            for (int i = 0; i < 4; i++)
            {
                if (_p[i].W >= 0f || (up >= 0 && Diagonal[up] != i)) continue;
                Vector3 d = Place(home[i], pos, yaw) - _p[i].At;
                float e = new Vector2(d.X, d.Z).Length() + Math.Abs(BodyTrack.Wrap(yaw - _p[i].Yaw)) / 30f * reach * 0.14f;
                if (e > need && e > best)
                {
                    best = e;
                    pick = i;
                }
            }
            if (pick >= 0 && (up < 0 || _p[up].W < 0.45f)) 
            {
                Raise(ref _p[pick], 0f);
                _p[pick].Own = true;
                _p[pick].Rate = 1f / StepSeconds;
            }
        }

        private static void Raise(ref Paw p, float w)
        {
            p.From = p.At;
            p.FromYaw = p.Yaw;
            p.W = p.W0 = w;
            p.Own = false;
        }

        private static void Land(ref Paw p, Vector3 home, Vector3 pos, float yaw, Vector3 vel, float yawRate, float after, float ahead, List<Solid> solids, float r)
        {
            p.At = Target(home, pos, yaw, vel, yawRate, after, ahead, solids, r);
            p.Yaw = yaw;
            p.W = -1f;
            p.Own = false;
        }

        /// <summary>Chỗ đặt chân: chỗ đứng của lúc chạm đất (`after` giây nữa), nhích trước nửa bước để giữa thì chống thân ở ngay trên bàn chân.</summary>
        private static Vector3 Target(Vector3 home, Vector3 pos, float yaw, Vector3 vel, float yawRate, float after, float ahead, List<Solid> solids, float r)
        {
            float t = after + ahead;
            Vector3 at = Place(home, pos + vel * t, yaw + Clamp(yawRate * t, -40f, 40f));
            if (solids != null)
                for (int i = 0; i < solids.Count; i++)
                    if (solids[i].Top > pos.Y + 0.1f && solids[i].PushFlat(at + new Vector3(0f, r, 0f), r, out Vector3 push)) at += push;
            return at;
        }

        private static Vector3 Place(Vector3 home, Vector3 pos, float yaw)
        {
            Vector3 w = pos + Rotate(Euler(0f, yaw, 0f), home);
            w.Y = pos.Y;
            return w;
        }
    }
}
