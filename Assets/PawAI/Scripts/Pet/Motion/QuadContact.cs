using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Phần chạm đất của thú 4 chân (24/12, Dat: "sửa nốt chỗ thân lún khi nằm"). Chạy SAU khi khớp đã trôi êm (PoseEase), trên đúng dáng sắp hiện:
    /// phần nào còn chìm thì chỉ nâng phần đó — thân nhấc cả bé, đầu gập cổ lên, chân co gối, tai và đuôi vắt lên mặt đất.
    /// Phép nâng tỉ lệ với độ chìm (chìm 0 thì xoay 0) rồi đi qua LiftFlow cho trôi êm: chỗ chạm đổi từ gót sang gối thì chân không bật.
    /// </summary>
    public abstract partial class QuadMotion
    {
        /// <summary>Cho phép chìm bấy nhiêu (m): đứng thì đệm chân lẫn trong cỏ, nằm thì da vừa chạm mặt đất.</summary>
        private const float StandSink = 0.012f, LieSink = 0.003f;

        protected override void Rise(float dt, ref MotionPose p)
        {
            _lying = false;
            if (Fit?.Skin == null || Body < 0 || SwimBlend > 0f || Hover > 0f) return;
            _lift ??= new LiftFlow(Rig, 34f);
            if (!Contacts(ref p) && _lift.Idle && Math.Max(Math.Max(_shrug[0], _shrug[1]), Math.Max(_shrug[2], _shrug[3])) < 1e-4f) return;   // đi, chạy, đứng: PawSteps đã giữ chân trên mặt đất
            float down = Math.Max(Math.Max(Clamp01(p.Lie), Clamp01(p.Sit)), Math.Max(Smooth(2f, 20f, MathF.Abs(p.RollSide)), Clamp01(p.Belly)));
            _lying = true;
            _sink = Lerp(StandSink, LieSink, Smooth(0f, 0.3f, down));

            Level(dt, Clamp01(p.Lie) * (1f - _air) * (1f - Clamp01(p.Belly)));   // ngửa bụng thì tựa trên lưng, bờm không phải chỗ tựa
            float torso = -TorsoLow() - Math.Max(_sink, Press * Math.Max(Clamp01(p.Lie), Clamp01(p.Sit)));
            if (torso < 0f) torso *= Clamp01(p.Lie) * (1f - _air);   // nằm mà bụng còn hở: hạ nốt cho da chạm đất
            RootPos += new Vector3(0f, torso * Scale, 0f);
            _lift.Begin();
            if (Neck >= 0 && Head >= 0) LiftHead();
            for (int i = 0; i < 4; i++)
                if (Legs[i].Upper >= 0) LiftLeg(Legs[i]);
            _lift.End(dt);
            for (int i = 0; i < 4; i++)
                if (Legs[i].Upper >= 0) Shrug(i, down, dt);
            // cổ chưa kịp ngẩng, chân chưa kịp co (đang lật người, đang bò dậy): chính chỗ đó đội cả bé lên phần còn thiếu
            float left = Head >= 0 ? -_sink - HeadLow(out _) : 0f;
            for (int i = 0; i < 4 && down > 0f; i++)
                if (Legs[i].Upper >= 0) left = Math.Max(left, -LegLow(Legs[i]) - _sink);
            left = Math.Max(0f, left);
            if (Lounge.Live) _prop = _propTo = Damp(_prop, left, 20f, dt);   // đang lăn chơi: chân nọ vừa thôi chống chân kia chống, đừng để cả bé nảy theo
            else
            {
                _propTo = Damp(_propTo, left, left > _propTo ? 110f : 14f, dt);   // đang hạ người mà 1 chân vướng đúng 1 khung: đội lên êm, hạ xuống từ từ, thân không giật lên rồi rơi lại
                _prop = Damp(_prop, _propTo, 70f, dt);
            }
            if (_prop > 0f) RootPos += new Vector3(0f, _prop * Scale, 0f);
        }

        /// <summary>Ngực to hơn hông (bờm, giáp vai) hay ngược lại: nằm xuống thì cả bé nghiêng nhẹ quanh ngực cho ngực và hông cùng tựa đất, không đầu nào lơ lửng.</summary>
        private void Level(float dt, float lie)
        {
            float want = 0f;
            if (lie > 0f && Chest >= 0)
            {
                float hip = SkinLow(Body, out _), bust = SkinLow(Chest, out _);
                if (Waist >= 0) hip = Math.Min(hip, SkinLow(Waist, out _));
                if (hip < 1e6f && bust < 1e6f) want = Clamp(MathF.Atan((hip - bust) / Math.Max(0.05f, TorsoLen)) / Deg, -14f, 18f) * Smooth(0.35f, 1f, lie);
            }
            _tiltTo = Damp(_tiltTo, want, 16f, dt);   // 2 lớp trễ: bắt đầu nghiêng êm, đang lật người thì không giật theo
            _tilt = Damp(_tilt, _tiltTo, 16f, dt);
            if (MathF.Abs(_tilt) < 0.02f || Chest < 0) return;
            Vector3 fwd = Rotate(RootRot, Rig.WorldPos[Chest] - Rig.WorldPos[Body]);
            fwd.Y = 0f;
            if (fwd.LengthSquared() < 1e-8f) return;
            Vector3 pivot = RootPos + Rotate(RootRot, Rig.WorldPos[Chest] * RootScale * Scale);
            Quaternion q = Axis(Vector3.Cross(Vector3.Normalize(fwd), Vector3.UnitY), _tilt);
            RootPos = pivot + Rotate(q, RootPos - pivot);
            RootRot = Quaternion.Normalize(q * RootRot);
        }

        /// <summary>Dáng này để Rise đo da và nâng (có trôi êm), SolveLeg khỏi tự nâng gối.</summary>
        private bool Contacts(ref MotionPose p) => Fit?.Skin != null && SwimBlend <= 0f && Hover <= 0f &&
            (Jump.On || Attacking || p.Lie > 0f || p.Sit > 0f || p.Belly > 0f || p.Crouch > 0f || p.Rear > 0f || p.Reach > 0f || MathF.Abs(p.RollSide) > 2f);

        private readonly float[] _shrug = new float[4], _kneeWay = new float[4];
        private float _sink, _tilt, _tiltTo, _prop, _propTo;
        private bool _lying;   // khung này có đo da với mặt đất (nằm, ngồi, lăn, nhảy, rình)
        private LiftFlow _lift, _drape;

        /// <summary>Thịt mềm vừa nảy xong mà xệ quá mặt đất: đẩy bẹp chỗ thịt đó lên; bẹp hết cỡ vẫn chìm thì thân nhích lên.</summary>
        private void Sag()
        {
            if (!_lying || Fit?.Skin == null) return;
            float allow = Math.Max(_sink, Press);
            if (Springs != null && Springs.Any)
            {
                Flatten(Waist, SoftFlesh.Belly, allow);
                Flatten(Chest, SoftFlesh.Bust, allow);
                Flatten(Body, SoftFlesh.Rump, allow);
            }
            float left = -TorsoLow() - allow;
            if (left > 0f) RootPos += new Vector3(0f, left * Scale, 0f);
        }

        private void Flatten(int host, string soft, float allow)
        {
            if (host < 0) return;
            float sunk = -SkinLow(host, out _) - allow;
            if (sunk > 0f) Springs.Press(soft, Up * sunk);
        }

        /// <summary>Đầu / cằm còn chìm: ngẩng cổ lên cho vừa chạm; cổ hết tầm thì nhấc cả bé.</summary>
        private void LiftHead()
        {
            for (int pass = 0; pass < 3; pass++)
            {
                float sunk = -_sink - HeadLow(out Vector3 at);
                if (sunk <= 0f) return;
                if (!Pry(Neck, at, sunk, 24f)) break;
                Rig.FkFrom(Neck);
            }
        }

        /// <summary>Chỗ thấp nhất của đầu; vành tai mềm nên được cúp xuống thêm 1 chút (Drape vuốt nốt).</summary>
        private float HeadLow(out Vector3 at)
        {
            float low = SkinLow(Head, out at);
            for (int e = 0; e < 2; e++)
            {
                int ear = e == 0 ? EarL : EarR;
                if (ear < 0) continue;
                float y = SkinLow(ear, out Vector3 q) + EarGive;
                if (y >= low) continue;
                low = y;
                at = q;
            }
            return low;
        }

        private const float EarGive = 0.014f;

        /// <summary>
        /// Xoay xương `bone` quanh khớp của nó cho điểm da `at` cao thêm `rise` (m), theo trục nâng nhanh nhất (gồm cả vặn quanh thân ống: vây đuôi đang đâm
        /// xuống thì ngả nằm ra). false = điểm nằm ngay dưới khớp, xoay cũng không lên được.
        /// </summary>
        private bool Pry(int bone, Vector3 at, float rise, float most)
        {
            Vector3 arm = at - Rig.WorldPos[bone], up = Up, axis = Vector3.Cross(arm, up);
            float gain = axis.Length();
            if (gain < 0.004f) return false;
            float deg = Math.Min(rise / gain / Deg, most) * Smooth(0.004f, 0.016f, gain);
            Rig.SetWorldRot(bone, Quaternion.Normalize(Axis(axis, deg) * Rig.WorldRot[bone]));
            return true;
        }

        // ---------------------------------------------------------------- chân

        /// <summary>Chân được chìm thêm bấy nhiêu (m) trước khi phải đội cả thân lên: bàn chân cứng, bắp đùi mềm bẹp được nhiều hơn.</summary>
        private const float PawGive = 0.006f, ThighGive = 0.008f;

        /// <summary>Chỗ thấp nhất của cả chân, đã trừ phần được bẹp.</summary>
        private float LegLow(Leg l)
        {
            float soft = Math.Min(Math.Min(SkinLow(l.Upper, out _), SkinLow(l.Mid, out _)) + ThighGive, FoldLow(l, out _) + FoldGive), paw = SkinLow(l.End, out _);
            if (l.Foot >= 0) paw = Math.Min(paw, SkinLow(l.Foot, out _));
            return Math.Min(soft, paw + PawGive);
        }

        /// <summary>Gót / bàn còn chìm: nhấc bàn chân lên, gối co lại; rồi tới đùi / cẳng: xoay gối ra ngoài.</summary>
        private void LiftLeg(Leg l)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                float sunk = -_sink - SkinLow(l.End, out _);
                if (l.Foot >= 0) sunk = Math.Max(sunk, -_sink - SkinLow(l.Foot, out _));
                if (sunk <= 0f) break;
                Reach(l, Roomy(l, Rig.WorldPos[l.Upper], Rig.WorldPos[l.End] + Up * sunk, 1f - _roll));
            }
            SwingKnee(l, _sink);
        }

        /// <summary>
        /// Nằm sát đất thì bả vai mèo trượt lên cao hơn lưng: khuỷu, đùi (nhất là chân đeo giáp) còn chìm thì khớp vai / háng nhích lên trong thịt,
        /// bàn chân đứng yên, khỏi phải chống khuỷu đội cả bụng khỏi mặt đất.
        /// </summary>
        private void Shrug(int i, float down, float dt)
        {
            Leg l = Legs[i];
            float low = Math.Min(Math.Min(SkinLow(l.Upper, out _), SkinLow(l.Mid, out _)), FoldLow(l, out _) + 0.5f * FoldGive);
            // bàn chân đứng yên nên khuỷu chỉ lên được chừng 0,6 quãng khớp vai trượt: trượt dư cho đủ
            _shrug[i] = Damp(_shrug[i], Clamp(1.7f * (-_sink - low), 0f, (l.Front ? 0.16f : 0.09f) * l.Len) * Smooth(0f, 0.3f, down), 18f, dt);
            if (_shrug[i] < 1e-4f) return;
            Vector3 end = Rig.WorldPos[l.End];
            float near = (end - Rig.WorldPos[l.Upper]).Length();   // cổ chân đang sát háng (co quắp lúc trở mình): nhích khớp thêm là cả chân quay ngoắt
            float up = _shrug[i] * Smooth(0.07f * l.Len, 0.22f * l.Len, near);
            Rig.Offset[l.Upper] += Rotate(Inv(Rig.ParentRot(l.Upper)), Up * up);
            Rig.FkFrom(l.Upper);
            Reach(l, end);
        }

        /// <summary>
        /// Dời khớp cuối của chân tới `goal`, giữ nguyên hướng gập gối và hướng bàn chân ĐANG HIỆN: chỉ xoay thêm phần chênh lệch
        /// (Ik2 dựng lại từ dáng nghỉ nên đang trôi êm mà gọi thì khớp xoắn sang dáng khác).
        /// </summary>
        private void Reach(Leg l, Vector3 goal)
        {
            Vector3 a = Rig.WorldPos[l.Upper], m = Rig.WorldPos[l.Mid], e = Rig.WorldPos[l.End];
            float l1 = (m - a).Length(), l2 = (e - m).Length();
            Vector3 d = goal - a;
            float len = d.Length();
            if (l1 < 1e-4f || l2 < 1e-4f || len < 1e-4f) return;
            Vector3 dir = d / len, was = e - a;
            float dist = Clamp(len, Math.Abs(l1 - l2) * 1.02f + 1e-4f, (l1 + l2) * 0.9995f);
            Quaternion swing = FromTo(was, dir);
            Vector3 knee = Rotate(swing, m - a);
            knee -= dir * Vector3.Dot(knee, dir);
            if (knee.LengthSquared() < 1e-10f)
            {
                knee = Rotate(Rig.WorldRot[l.Upper], new Vector3(0f, 0f, l.Front ? -1f : 1f));
                knee -= dir * Vector3.Dot(knee, dir);
                if (knee.LengthSquared() < 1e-10f) return;
            }
            knee = Vector3.Normalize(knee);
            float cos = Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f), sin = MathF.Sqrt(Math.Max(0f, 1f - cos * cos));
            Vector3 m1 = a + (dir * cos + knee * sin) * l1, e1 = a + dir * dist;
            Quaternion mid = Rig.WorldRot[l.Mid], end = Rig.WorldRot[l.End], foot = l.Foot >= 0 ? Rig.WorldRot[l.Foot] : Quaternion.Identity;
            Quaternion q1 = FromTo(m - a, m1 - a);
            Rig.SetWorldRot(l.Upper, Quaternion.Normalize(q1 * Rig.WorldRot[l.Upper]));
            Rig.FkBone(l.Mid);
            Rig.SetWorldRot(l.Mid, Quaternion.Normalize(FromTo(Rotate(q1, e - m), e1 - Rig.WorldPos[l.Mid]) * q1 * mid));
            PlaceFoot(l, end, foot);
        }

        private void PlaceFoot(Leg l, Quaternion end, Quaternion foot)
        {
            Rig.FkBone(l.End);
            Rig.SetWorldRot(l.End, end);
            if (l.Foot < 0) return;
            Rig.FkBone(l.Foot);
            Rig.SetWorldRot(l.Foot, foot);
        }

        /// <summary>Đùi / cẳng chân chìm quá `allow`: xoay gối (khuỷu) quanh đường nối khớp háng – cổ chân cho lên cao, bàn chân đứng yên.</summary>
        private void SwingKnee(Leg l, float allow)
        {
            if (Fit?.Skin == null) return;   // model khối tạm, loài chưa đo da: không có gì để nâng
            int leg = l.Front ? l.Side < 0f ? FL : FR : l.Side < 0f ? BL : BR;
            float turned = 0f, way = _kneeWay[leg];   // khung trước xoay về bên nào thì giữ bên đó: chỗ chìm nằm ngay dưới trục mà đổi bên từng khung là gối quét nửa vòng
            _kneeWay[leg] = 0f;
            for (int pass = 0; pass < 4 && turned < 80f; pass++)
            {
                float a = SkinLow(l.Upper, out Vector3 at), b = SkinLow(l.Mid, out Vector3 bt), low = Math.Min(a, b);
                if (-low <= allow) return;
                if (b < a) at = bt;
                float fold = FoldLow(l, out Vector3 ft) + 0.5f * FoldGive;
                if (fold < low)
                {
                    low = fold;
                    at = ft;
                }
                Vector3 axis = Rig.WorldPos[l.End] - Rig.WorldPos[l.Upper];
                if (axis.LengthSquared() < 1e-8f) return;
                axis = Vector3.Normalize(axis);
                float gain = Vector3.Dot(Vector3.Cross(axis, at - Rig.WorldPos[l.Upper]), Up);
                if (way != 0f && gain * way < 0f && MathF.Abs(gain) < 0.3f * Rig.Length(l.Mid, l.End)) gain = way * Math.Max(0.012f, MathF.Abs(gain));
                if (MathF.Abs(gain) < 0.004f) return;   // chân duỗi thẳng: xoay cũng không lên
                float deg = Clamp((-allow - low) / gain / Deg, -25f, 25f) * Smooth(0.004f, 0.016f, MathF.Abs(gain));
                turned += MathF.Abs(deg);
                if (deg != 0f) way = _kneeWay[leg] = MathF.Sign(deg);
                Quaternion q = Axis(axis, deg), mid = Rig.WorldRot[l.Mid], end = Rig.WorldRot[l.End], foot = l.Foot >= 0 ? Rig.WorldRot[l.Foot] : Quaternion.Identity;
                Rig.SetWorldRot(l.Upper, Quaternion.Normalize(q * Rig.WorldRot[l.Upper]));
                Rig.FkBone(l.Mid);
                Rig.SetWorldRot(l.Mid, Quaternion.Normalize(q * mid));
                PlaceFoot(l, end, foot);
            }
        }

        // ---------------------------------------------------------------- tai, đuôi

        /// <summary>Sau khi đuôi, tai đã chạy trễ xong: da thật (vây đuôi, chùm lông chóp, vành tai) còn đâm xuống đất thì vắt lên mặt đất.</summary>
        private void Drape(float dt, ref MotionPose p)
        {
            if (Fit?.Skin == null || SwimBlend > 0f || Hover > 0f) return;
            _drape ??= new LiftFlow(Rig, 60f);
            bool low = MathF.Abs(p.RollSide) > 2f || p.Lie > 0.01f;
            int tail = Plank.HasValue ? 0 : Tail.Length;   // ngồi ván xích đu: chóp đuôi buông dưới mặt ván là đúng
            for (int i = 0; i < tail && !low; i++) low = SkinLow(Tail[i], out _) < -2f * LieSink;   // đo da thật, không theo độ cao khớp: chùm lông chóp đuôi dài hơn cả đốt
            if (!low && _drape.Idle) return;   // đứng, đi: tai và đuôi ở trên cao
            _drape.Begin();
            LiftEar(EarL);
            LiftEar(EarR);
            for (int i = 0; i < tail; i++)
            {
                int b = Tail[i], next = i + 1 < Tail.Length ? Tail[i + 1] : -1;
                Quaternion keep = next >= 0 ? Rig.WorldRot[next] : Quaternion.Identity;
                bool moved = false;
                for (int pass = 0; pass < 3; pass++)
                {
                    float sunk = -LieSink * 2f - SkinLow(b, out Vector3 at);
                    if (sunk <= 0f || !Pry(b, at, sunk, 30f)) break;
                    moved = true;
                    if (next < 0) continue;
                    Rig.FkBone(next);   // đốt sau giữ hướng cũ, chỉ nhích lên theo: đuôi vẫn mềm, không ngóc cả khúc
                    Rig.SetWorldRot(next, keep);
                }
                if (moved) Rig.FkFrom(next >= 0 ? next : b);
            }
            _drape.End(dt);
        }

        private void LiftEar(int ear)
        {
            if (ear < 0) return;
            for (int pass = 0; pass < 3; pass++)
            {
                float a = SkinLow(ear, out Vector3 at);
                int tip = Rig[Rig.Names[ear] + "_tip"];
                if (tip >= 0)
                {
                    float b = SkinLow(tip, out Vector3 bt);
                    if (b < a)
                    {
                        a = b;
                        at = bt;
                    }
                }
                float sunk = -LieSink * 2f - a;
                if (sunk <= 0f || !Pry(ear, at, sunk, 35f)) return;
                Rig.FkFrom(ear);
            }
        }
    }
}
