using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Bộ dựng chung cho thú 4 chân thân da liền (Mèo, Hổ, Rồng — Phase 20.4):
    ///  * dáng đi theo nhịp từng chân (đi bộ chéo 4 nhịp → chạy nảy 2 chân trước / 2 chân sau, hoặc chạy kiệu), bàn chân đứng thì bám đất,
    ///    nhấc thì vẽ vòng cung, IK 2 đốt tự gập khuỷu ra sau / gối ra trước;
    ///  * thân sau xoay quanh hông: rình (hạ thấp), ngồi (mông chạm đất, ngực vẫn cao), nằm (bụng chạm đất, chân trước duỗi kiểu nhân sư),
    ///    chồm (đứng 2 chân sau, 2 chân trước co trước ngực), cong / võng lưng, lưng uốn theo nhịp chạy;
    ///  * cổ + đầu giữ thăng bằng (thân nhún mà mắt vẫn nhìn thẳng), tai cụp / giật, hàm há, đuôi sóng chạy từ gốc ra chóp.
    /// Lớp con (FelineMotion, DragonMotion) chọn thông số + dáng ra đòn / tập tính riêng.
    /// </summary>
    public abstract class QuadMotion : CreatureMotion
    {
        protected struct Leg
        {
            public int Upper, Mid, End, Foot;   // Foot ≥ 0: khớp cuối của IK là cổ chân (End), bàn chân (Foot) nối sau — chân sau họ mèo
            public bool Front;
            public float Side;                  // −1 trái, +1 phải
            public Vector3 Home;                // chỗ bàn chân lúc đứng (toạ độ model)
            public Vector3 EndToFoot;           // cổ chân → bàn chân lúc nghỉ
            public float Len;                   // tổng chiều dài chân
        }

        protected const int FL = 0, FR = 1, BL = 2, BR = 3;
        protected readonly Leg[] Legs = new Leg[4];
        protected readonly int Body, Waist, Chest, Neck, NeckMid, Head, Jaw, EarL, EarR;
        protected readonly List<int> Heads = new List<int>(), Necks = new List<int>(), NeckMids = new List<int>(), Jaws = new List<int>();
        protected readonly int[] Tail;
        private readonly Vector3[] _tailLat;
        protected readonly float HipH, LegH, FrontLen, BackLen, NeckLen, TorsoLen;
        protected readonly float CrouchDrop, SitDrop, LieDrop;
        protected float SitPitch;

        // ---- nhịp bước
        protected float Gait, Run;
        protected float GBob, GPitch, GRoll, GYaw, GFlex, GLeap;
        private float _hz = 1f, _v;

        // ---- thông số theo loài (lớp con đặt)
        protected float WalkHz = 1.6f, RunHz = 3f, RunFrom = 1.4f, RunTo = 3.2f, Stab = 0.75f, HeadBase;
        protected float MaxStride = 0.75f, RearPitch = 38f, ArchDeg = 14f;
        protected float[] WalkOff = { 0.25f, 0.75f, 0f, 0.5f };   // FL, FR, BL, BR: đi bộ 4 nhịp (sau trái → trước trái → sau phải → trước phải)
        protected float[] RunOff = { 0f, 0.06f, 0.5f, 0.56f };    // chạy nảy (mèo): 2 chân trước gần cùng lúc, 2 chân sau nửa nhịp sau
        protected float TailRate = 2.4f, TailAmp = 6f, TailBaseLift, TailSpread = 0.35f, TailCurlDeg = 34f, TailTipCurl;
        protected float NeckShare = 0.4f;

        protected QuadMotion(SculptSpec spec, SpeciesDef def, int seed) : base(spec, def, seed)
        {
            Body = Rig[SpeciesBones.Body];
            Waist = Rig["waist"];
            Chest = Rig[SpeciesBones.Chest];
            for (int n = 1; n <= 3; n++)
            {
                int h = Rig[SpeciesBones.HeadN(n)];
                if (h < 0) break;
                Heads.Add(h);
                Necks.Add(Rig[SpeciesBones.NeckN(n)]);
                NeckMids.Add(Rig[SpeciesBones.NeckN(n) + "_mid"]);
                Jaws.Add(Rig[SpeciesBones.JawN(n)]);
            }
            Head = Heads.Count > 0 ? Heads[0] : -1;
            Neck = Necks.Count > 0 ? Necks[0] : -1;
            NeckMid = NeckMids.Count > 0 ? NeckMids[0] : -1;
            Jaw = Jaws.Count > 0 ? Jaws[0] : -1;
            EarL = Rig[SpeciesBones.EarL];
            EarR = Rig[SpeciesBones.EarR];
            string[] names = { SpeciesBones.LegFL, SpeciesBones.LegFR, SpeciesBones.LegBL, SpeciesBones.LegBR };
            for (int i = 0; i < 4; i++)
            {
                var l = new Leg { Upper = Rig[names[i]], Mid = Rig[SpeciesBones.Lower(names[i])], Front = i < 2, Side = i % 2 == 0 ? -1f : 1f };
                int hock = Rig[names[i] + "_hock"], foot = Rig[SpeciesBones.Foot(names[i])];
                if (hock >= 0)
                {
                    l.End = hock;
                    l.Foot = foot;
                }
                else
                {
                    l.End = foot;
                    l.Foot = -1;
                }
                if (l.Upper >= 0 && l.Mid >= 0 && l.End >= 0)
                {
                    int paw = l.Foot >= 0 ? l.Foot : l.End;
                    l.Home = Rig.Rest[paw];
                    l.EndToFoot = l.Foot >= 0 ? Rig.Rest[l.Foot] - Rig.Rest[l.End] : Vector3.Zero;
                    l.Len = Rig.Length(l.Upper, l.Mid) + Rig.Length(l.Mid, l.End) + l.EndToFoot.Length() * 0.5f;
                }
                else l.Upper = -1;
                Legs[i] = l;
            }

            // đuôi: tail_0 → tail_n (gốc → chóp)
            var tail = new List<int>();
            for (int i = 0; ; i++)
            {
                int t = Rig[SpeciesBones.TailN(i)];
                if (t < 0) break;
                tail.Add(t);
            }
            Tail = tail.ToArray();
            _tailLat = new Vector3[Tail.Length];
            int tip = Rig[SpeciesBones.SocketTailTip];
            for (int i = 0; i < Tail.Length; i++)
            {
                Vector3 next = i + 1 < Tail.Length ? Rig.Rest[Tail[i + 1]] : tip >= 0 ? Rig.Rest[tip] : Rig.Rest[Tail[i]] - Vector3.UnitZ * 0.05f;
                Vector3 d = next - Rig.Rest[Tail[i]];
                Vector3 lat = Vector3.Cross(d, Vector3.UnitX);
                _tailLat[i] = lat.LengthSquared() > 1e-8f ? Vector3.Normalize(lat) : Vector3.UnitY;
            }

            // số đo thân lúc nghỉ
            HipH = Body >= 0 ? Rig.Rest[Body].Y : 0.25f;
            float backPaw = Legs[BL].Upper >= 0 ? Legs[BL].Home.Y : 0.03f;
            LegH = Math.Max(0.05f, HipH - backPaw);
            FrontLen = Legs[FL].Upper >= 0 ? Legs[FL].Len : LegH;
            BackLen = Legs[BL].Upper >= 0 ? Legs[BL].Len : LegH;
            NeckLen = Neck >= 0 && Head >= 0 ? (Rig.Rest[Head] - Rig.Rest[Neck]).Length() : 0.1f;
            TorsoLen = Body >= 0 && Chest >= 0 ? Math.Abs(Rig.Rest[Chest].Z - Rig.Rest[Body].Z) : 0.25f;
            CrouchDrop = 0.3f * LegH;
            SitDrop = 0.5f * LegH;
            LieDrop = 0.7f * LegH;
            SitPitch = SolveSitPitch();
        }

        protected override float BodyCenter => HipH * 0.9f;

        protected override float PivotHeight(ref MotionPose p) =>
            Math.Max(0.02f, BodyCenter - Clamp01(p.Lie) * LieDrop - Clamp01(p.Sit) * SitDrop * 0.5f - Clamp01(p.Crouch) * CrouchDrop * 0.5f);

        /// <summary>Góc ngửa thân khi ngồi sao cho vai vẫn ở độ cao lúc đứng (2 chân trước thẳng, vẫn chạm đất).</summary>
        private float SolveSitPitch()
        {
            if (Body < 0 || Legs[FL].Upper < 0) return 30f;
            Vector3 h = Rig.Rest[Body], s = Rig.Rest[Legs[FL].Upper];
            Vector3 rel = s - h;
            float want = s.Y, best = 30f, err = float.MaxValue;
            for (float a = 0f; a <= 70f; a += 0.5f)
            {
                Vector3 r = Rotate(Euler(-a, 0f, 0f), rel);
                float y = h.Y - SitDrop + r.Y;
                float e = Math.Abs(y - want);
                if (e < err)
                {
                    err = e;
                    best = a;
                }
            }
            return best;
        }

        // ================================================================ nhịp bước

        /// <summary>Phase 24: thú 4 chân thêm chân vào cử chỉ — gãi bằng chân sau, ngồi no vỗ chân trước, nằm phịch duỗi chân.</summary>
        protected override void EmotePose(PetEmote e, float t, float m, ref MotionPose p)
        {
            base.EmotePose(e, t, m, ref p);
            switch (e)
            {
                case PetEmote.Scratch:   // chân sau phải gãi nhanh lên mạn sườn / sau tai
                {
                    float up = Hold(t, 0.18f, 0.82f);
                    float kick = MathF.Sin(t * 60f);
                    p.LiftBL = Math.Max(p.LiftBL, up);   // chân sau trái (phía camera vườn hay nhìn: 3/4 trước-trái)
                    p.PawBL += new Vector3(-0.1f, 0.85f + 0.18f * kick, 0.95f + 0.12f * kick) * L * up;
                    p.HeadRoll += 14f * up;
                    break;
                }
                case PetEmote.ButtWiggle:   // 2 chân sau nhịp nhịp tại chỗ
                {
                    float c = Hold(t, 0.15f, 0.9f);
                    float step = MathF.Sin(t * 36f);
                    p.LiftBL = Math.Max(p.LiftBL, Math.Max(0f, step) * 0.25f * c);
                    p.LiftBR = Math.Max(p.LiftBR, Math.Max(0f, -step) * 0.25f * c);
                    break;
                }
                case PetEmote.PawBat:   // vờn bóng (Dat 12/12: mềm như mèo vờn): giơ chân lên êm, lơ lửng run run, vỗ cong xuống chạm bóng, thu chân về êm
                {
                    float side = PawLeft ? -1f : 1f;
                    float contact = PetEmotes.PawBatContact;
                    float lift = Smooth(0f, 0.3f, t) * (1f - Smooth(contact + 0.1f, 1f, t));
                    float strike = Smooth(contact - 0.24f, contact, t) * (1f - Smooth(contact, contact + 0.36f, t));
                    float hover = MathF.Sin(t * 19f) * Bell(Clamp01((t - 0.1f) / (contact - 0.2f))) * (1f - strike);
                    Vector3 paw = new Vector3(side * (0.05f * lift - 0.2f * strike), 0.9f * lift - 0.72f * strike + 0.05f * hover, 0.28f * lift + 0.5f * strike) * L;
                    if (PawLeft)
                    {
                        p.PawFL += paw;
                        p.LiftFL = Math.Max(p.LiftFL, lift);
                    }
                    else
                    {
                        p.PawFR += paw;
                        p.LiftFR = Math.Max(p.LiftFR, lift);
                    }
                    p.Rear += 0.12f * lift;
                    p.BodyRoll += side * (3.5f * lift - 1.5f * strike);
                    break;
                }
                case PetEmote.SwipeRight:
                case PetEmote.SwipeLeft:   // cào: chân trước giơ cao ra trước + xòe ra ngoài, rồi chém chéo xuống vào trong
                {
                    SwipeMotion.At(t, out float raise, out float strike, out float settle);
                    float k = 1f - settle, side = PawLeft ? -1f : 1f;
                    Vector3 paw = new Vector3(side * (0.25f * raise - 0.55f * strike), 1.25f * raise - 1.05f * strike, 0.45f * raise + 0.35f * strike) * (L * k);
                    if (PawLeft)
                    {
                        p.PawFL += paw;
                        p.LiftFL = Math.Max(p.LiftFL, raise * k);
                    }
                    else
                    {
                        p.PawFR += paw;
                        p.LiftFR = Math.Max(p.LiftFR, raise * k);
                    }
                    p.Rear += 0.3f * raise * k;
                    break;
                }
                case PetEmote.Crunch:   // hạt: cúi vào tô ngoạm 1 ngụm, ngẩng nửa chừng nhai rộp rộp
                {
                    float dip = Smooth(0f, 0.22f, t) * (1f - Smooth(0.35f, 0.55f, t));
                    float chew = Smooth(0.35f, 0.5f, t) * (1f - Smooth(0.88f, 1f, t));
                    p.Crouch += 0.22f * dip + 0.1f * chew;
                    p.HeadPitch += 42f * dip + 16f * chew;
                    p.NeckReach += 0.32f * dip + 0.1f * chew;
                    p.Jaw += 18f * dip * Bell(Clamp01(t / 0.3f)) + MathF.Abs(MathF.Sin(t * Pi * 5f)) * 14f * chew;   // 17/12: thưa lại, hàm khép ở 3/5, 4/5 = mốc tiếng nhai (MealCues)
                    p.EarBack += 0.15f * (dip + chew);
                    break;
                }
                case PetEmote.Gnaw:   // cá: cúi, nghiêng đầu sang 1 bên gặm (răng hàm), rồi giật đầu ra sau xé miếng
                {
                    float side = PawLeft ? -1f : 1f;
                    float down = Hold(t, 0.12f, 0.82f);
                    float tug = Bell(Clamp01((t - 0.55f) / 0.25f));
                    p.Crouch += 0.26f * down;
                    p.HeadPitch += 46f * down - 22f * tug;
                    p.NeckReach += 0.34f * down - 0.12f * tug;
                    p.HeadRoll += side * 26f * down;
                    p.HeadYaw += side * 10f * down + MathF.Sin(t * 18f) * 4f * tug;
                    p.Jaw += (10f + MathF.Abs(MathF.Sin(t * Pi * 4f)) * 18f) * down;
                    p.LiftFL = Math.Max(p.LiftFL, 0.08f * down);   // tì chân trước giữ con cá
                    p.PawFL += new Vector3(0f, 0.02f, 0.16f) * L * down;
                    p.Rear -= 0.04f * tug;
                    p.EarBack += 0.25f * down;
                    break;
                }
                case PetEmote.Nibble:   // quả: cúi cắn 1 miếng nhỏ, ngẩng lên nhai chóp chép, đầu hơi nghiêng
                {
                    float bite = Bell(Clamp01(t / 0.35f));
                    float chew = Smooth(0.3f, 0.45f, t) * (1f - Smooth(0.85f, 1f, t));
                    p.Crouch += 0.18f * bite;
                    p.HeadPitch += 36f * bite + 4f * chew;
                    p.NeckReach += 0.28f * bite;
                    p.Jaw += 14f * bite + MathF.Abs(MathF.Sin(t * Pi * 4f)) * 10f * chew;
                    p.HeadRoll += 9f * chew;
                    break;
                }
                case PetEmote.Lap:   // sữa / nước: khom thấp, đầu sát mặt nước, lưỡi liếm chụt chụt (hàm mở khép nhanh, đầu nhún theo)
                {
                    float low = Hold(t, 0.1f, 0.9f);
                    float lick = MathF.Abs(MathF.Sin(t * Pi * 5f));
                    p.Crouch += 0.34f * low;
                    p.HeadPitch += (50f + 5f * lick) * low;
                    p.NeckReach += 0.38f * low;
                    p.Jaw += 12f * lick * low;
                    p.EarBack += 0.12f * low;
                    p.TailWag += 0.3f * low;
                    break;
                }
                case PetEmote.Gobble:   // ăn vội: rúc mặt vào tô, đầu lắc qua lại, ngoạm liên hồi
                {
                    float dive = Hold(t, 0.08f, 0.9f);
                    float shake = MathF.Sin(t * Pi * 3f);   // 17/12: lắc thưa lại (cả lượt giờ dài bằng 1 miếng)
                    p.Crouch += 0.3f * dive;
                    p.HeadPitch += (52f + 8f * MathF.Abs(shake)) * dive;
                    p.NeckReach += 0.42f * dive;
                    p.HeadYaw += shake * 14f * dive;
                    p.HeadRoll += shake * 10f * dive;
                    p.Jaw += MathF.Abs(MathF.Sin(t * Pi * 5f)) * 22f * dive;
                    p.BodyRoll += shake * 3f * dive;
                    p.TailWag += 0.8f * dive;
                    break;
                }
                case PetEmote.WashFace:   // ăn xong từ tốn: ngồi, giơ chân trước lên liếm, rồi vuốt mặt 2 lần
                {
                    float sit = Hold(t, 0.1f, 0.9f);
                    float raise = Smooth(0.12f, 0.28f, t) * (1f - Smooth(0.86f, 0.98f, t));
                    float lick = Smooth(0.25f, 0.3f, t) * (1f - Smooth(0.48f, 0.53f, t));
                    float wipe = Smooth(0.5f, 0.55f, t) * (1f - Smooth(0.84f, 0.88f, t));
                    float stroke = MathF.Sin((t - 0.5f) * Pi * 2f / 0.17f);
                    p.Sit += 0.9f * sit;
                    p.LiftFR = Math.Max(p.LiftFR, raise);
                    p.PawFR += new Vector3(-0.08f, 1.05f + 0.12f * stroke * wipe, 0.32f) * L * raise;
                    p.HeadPitch += 24f * lick - 6f * wipe + stroke * 8f * wipe;
                    p.HeadRoll += -18f * wipe;
                    p.Jaw += MathF.Abs(MathF.Sin(t * Pi * 8f)) * 12f * lick;
                    p.TailCurl += 0.3f * sit;
                    break;
                }
                case PetEmote.Flop:   // nằm duỗi: 2 chân trước thò ra trước
                {
                    float lie = Hold(t, 0.1f, 0.88f);
                    p.PawFL += new Vector3(0f, 0f, 0.35f) * L * lie;
                    p.PawFR += new Vector3(0f, 0f, 0.35f) * L * lie;
                    break;
                }
            }
        }

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            _v = Speed / Math.Max(0.3f, Scale);
            float runGoal = m > 0.05f ? Smooth(RunFrom, RunTo, _v) : 0f;
            Run = Damp(Run, runGoal, 3f, dt);
            _hz = Lerp(WalkHz, RunHz, Run) * (0.6f + 0.4f * m) * (1f - 0.3f * Clamp01(Prowl));
            if (m > 0.01f) Gait += dt * _hz;
            float ph = Gait * Tau;
            float walk = m * (1f - Run), run = m * Run;
            GBob = -0.03f * LegH * walk * (0.5f + 0.5f * MathF.Cos(2f * ph)) - 0.05f * LegH * run * (0.5f + 0.5f * MathF.Cos(ph));
            GLeap = 0.12f * LegH * run * Math.Max(0f, MathF.Sin(ph - 0.5f));
            GFlex = 16f * run * MathF.Sin(ph);
            GPitch = 2f * walk * MathF.Sin(2f * ph) + 5f * run * MathF.Sin(ph + 1.2f);
            GRoll = 2.5f * walk * MathF.Sin(ph);
            GYaw = 4f * walk * MathF.Sin(ph);
            p.Leap += GLeap;
            p.TailWag += 0.25f * m;
            float prowl = Clamp01(Prowl);
            if (prowl > 0f)   // đi rình: hạ thấp người, đầu vươn thấp, tai dựng, đuôi buông duỗi
            {
                p.Crouch += 0.75f * prowl;
                p.NeckReach += 0.4f * prowl;
                p.HeadPitch -= 5f * prowl;
                p.EarBack -= 0.3f * prowl;
                p.TailLift -= 20f * prowl;
            }
        }

        /// <summary>Vị trí bàn chân theo nhịp: đứng (bám đất, lùi dần so với thân) / nhấc (vòng cung ra trước).</summary>
        protected static void FootCycle(float f, float duty, float stride, float lift, out float z, out float y, out float swing)
        {
            if (f < duty)
            {
                float s = f / duty;
                z = stride * (0.5f - s);
                y = 0f;
                swing = 0f;
                return;
            }
            float w = (f - duty) / (1f - duty);
            z = stride * (-0.5f + Smooth(w));
            y = lift * Bell(w);
            swing = Bell(w);
        }

        // ================================================================ dựng xương

        protected override void Solve(float dt, float m, ref MotionPose p)
        {
            float rear = Clamp01(p.Rear), sit = Clamp01(p.Sit) * (1f - Clamp01(p.Lie)), lie = Clamp01(p.Lie), crouch = Clamp01(p.Crouch);
            float bend = Clamp(p.Bend, -80f, 80f);
            if (Body >= 0)
            {
                float drop = p.Drop + GBob - crouch * CrouchDrop - sit * SitDrop - lie * LieDrop;
                float pitch = p.BodyPitch + GPitch - rear * RearPitch - sit * SitPitch + crouch * 3f;
                Rig.Offset[Body] = new Vector3(0f, drop, 0f);
                Rig.Local[Body] = Euler(pitch, p.BodyYaw + p.Wiggle + GYaw * 0.4f + bend * 0.35f, p.BodyRoll + GRoll);
            }
            float arch = Clamp(p.Arch, -1f, 1f) * ArchDeg;
            // cong chữ C (đuổi đuôi): hông quay ra (đuôi văng về phía bụng cong), eo + ngực quay vào — đầu và đuôi chụm về 1 bên
            if (Waist >= 0) Rig.Local[Waist] = Euler(-arch - GFlex * 0.5f, GYaw * 0.6f - bend * 0.5f, 0f);
            if (Chest >= 0) Rig.Local[Chest] = Euler(arch * 1.3f - GFlex * 0.5f + crouch * 4f + sit * SitPitch * 0.25f, -GYaw * 0.5f - bend * 0.5f, -GRoll * 0.5f);
            Rig.Fk();
            for (int i = 0; i < 4; i++) SolveLeg(i, m, ref p);
            SolveHead(ref p);
            SolveFace(dt, ref p);
            SolveTail(m, ref p);
            SolveExtra(dt, m, ref p);
        }

        private Vector3 PawOf(int i, ref MotionPose p) => i == FL ? p.PawFL : i == FR ? p.PawFR : i == BL ? p.PawBL : p.PawBR;

        private float LiftOf(int i, ref MotionPose p) => i == FL ? p.LiftFL : i == FR ? p.LiftFR : i == BL ? p.LiftBL : p.LiftBR;

        private void SolveLeg(int i, float m, ref MotionPose p)
        {
            Leg l = Legs[i];
            if (l.Upper < 0) return;
            float f = Frac(Gait + Lerp(WalkOff[i], RunOff[i], Run));
            float duty = Lerp(0.64f, 0.38f, Run);
            float stride = Math.Min(_v * duty / Math.Max(0.5f, _hz), MaxStride * l.Len) * m;
            float lift = (0.18f + 0.22f * Run) * l.Len * m * (l.Front ? 1.1f : 1f);
            FootCycle(f, duty, stride, lift, out float gz, out float gy, out float swing);
            Vector3 paw = PawOf(i, ref p);
            float lifted = Clamp01(Math.Max(LiftOf(i, ref p), Math.Max(p.Tuck, p.Reach)));
            if (l.Front) lifted = Math.Max(lifted, Clamp01(p.Rear * 1.15f));

            // bám đất
            Vector3 ground = l.Home + new Vector3(paw.X, gy + paw.Y, gz + paw.Z);
            ground.Z += (l.Front ? -0.08f * p.Sit + 0.5f * p.Lie : 0.28f * p.Sit + 0.32f * p.Lie) * l.Len;
            ground.Y = Math.Max(ground.Y, l.Home.Y * 0.8f);

            // theo thân (đã nhấc khỏi đất)
            int par = Rig.Parent[l.Upper];
            Quaternion pw = par >= 0 ? Rig.WorldRot[par] : Quaternion.Identity;
            Vector3 local = l.Home - Rig.Rest[l.Upper] + paw;
            if (p.Tuck > 0f) local += (l.Front ? new Vector3(0f, 0.42f, -0.1f) : new Vector3(0f, 0.42f, 0.14f)) * l.Len * p.Tuck;
            if (p.Reach > 0f) local += (l.Front ? new Vector3(0f, 0.1f, 0.8f) : new Vector3(0f, 0.15f, -0.65f)) * l.Len * p.Reach;
            if (l.Front && p.Rear > 0f) local += new Vector3(0f, 0.34f, 0.24f) * l.Len * Clamp01(p.Rear);
            Rig.FkBone(l.Upper);
            Vector3 carried = Rig.WorldPos[l.Upper] + Rotate(pw, local);
            Vector3 target = Vector3.Lerp(ground, carried, lifted);

            float pawPitch = l.Front ? 32f * swing : -16f * swing;   // bước: bàn trước cụp lại, bàn sau đạp đất
            Quaternion endRot = Slerp(Euler(pawPitch, 0f, 0f), pw, lifted);
            Vector3 pole = Rotate(pw, l.Front ? -Vector3.UnitZ : Vector3.UnitZ);
            if (l.Foot >= 0)
            {
                Rig.Ik2(l.Upper, l.Mid, l.End, target - Rotate(endRot, l.EndToFoot), pole, endRot);
                Rig.FkBone(l.Foot);
            }
            else Rig.Ik2(l.Upper, l.Mid, l.End, target, pole, endRot);
        }

        /// <summary>Cổ + đầu: hướng đầu = khung ổn định (trộn giữa hướng ngực và thẳng đứng) × góc đầu; chia đều cho các đốt cổ.</summary>
        protected void SolveHead(ref MotionPose p)
        {
            if (Head < 0) return;
            for (int k = 0; k < Heads.Count; k++)
            {
                int head = Heads[k], neck = Necks[k], mid = NeckMids[k];
                int top = neck >= 0 ? Rig.Parent[neck] : Rig.Parent[head];
                Quaternion cw = top >= 0 ? Rig.WorldRot[top] : Quaternion.Identity;
                float own = Heads.Count > 1 ? MathF.Sin(Clock * 1.3f + k * 2.1f) * 8f : 0f;   // nhiều đầu: mỗi đầu ngó 1 kiểu
                Quaternion want = Slerp(cw, Quaternion.Identity, Stab) * Euler(p.HeadPitch + HeadBase + own * 0.3f, p.HeadYaw + own, p.HeadRoll)
                                  * Inv(FaceRest);   // model gen sẵn đầu ngoái: bù để mặt nhìn đúng hướng muốn
                Quaternion rel = Inv(cw) * want;
                float reach = Clamp(p.NeckReach, -1f, 1f), raise = Clamp(p.NeckRaise, -1f, 1f);
                if (neck >= 0)
                {
                    Quaternion extra = Euler(reach * 20f - raise * 16f, 0f, 0f);
                    Quaternion n1 = extra * Slerp(Quaternion.Identity, rel, NeckShare);
                    Rig.Local[neck] = n1;
                    Rig.Offset[neck] = new Vector3(0f, raise * 0.25f, reach * 0.3f) * NeckLen;
                    Quaternion rest = Inv(n1) * rel;
                    if (mid >= 0)
                    {
                        Quaternion n2 = Euler(raise * 22f - reach * 6f, 0f, 0f) * Slerp(Quaternion.Identity, rest, 0.45f);
                        Rig.Local[mid] = n2;
                        rest = Inv(n2) * rest;
                    }
                    Rig.Local[head] = rest;
                }
                else Rig.Local[head] = rel;
            }
            Rig.Fk();
        }

        /// <summary>Hàm, tai.</summary>
        protected virtual void SolveFace(float dt, ref MotionPose p)
        {
            foreach (int j in Jaws)
                if (j >= 0) Rig.Local[j] = Euler(Clamp(p.Jaw, 0f, 42f), 0f, 0f);
            float back = Clamp(Droop * 0.6f + p.EarBack + SleepBlend * 0.5f, -0.6f, 1.2f);
            float fl = EarFlick(dt, -1f), fr = EarFlick(0f, 1f);
            if (EarL >= 0) Rig.Local[EarL] = Euler(-back * 28f + MathF.Sin(Clock * 2f) * 2f, 0f, back * 26f + fl);
            if (EarR >= 0) Rig.Local[EarR] = Euler(-back * 28f + MathF.Sin(Clock * 2f + 1f) * 2f, 0f, -(back * 26f + fr));
        }

        /// <summary>Đuôi: sóng chạy từ gốc ra chóp + vẫy khi vui / được vuốt ve, buông khi buồn, vung khi quất, quấn quanh người khi ngồi / ngủ.</summary>
        protected void SolveTail(float m, ref MotionPose p)
        {
            int n = Tail.Length;
            if (n == 0) return;
            float happy = 1f - Droop;
            float rate = TailRate + 6f * Petted + p.TailWag * 4f;
            float amp = (TailAmp + 12f * Petted + 5f * m + p.TailWag * 16f) * (0.4f + 0.6f * happy) * (1f - 0.8f * SleepBlend);
            float lift0 = TailBaseLift + p.TailLift - Droop * 18f - SleepBlend * 8f;
            float gaitWave = Gait * Tau;
            for (int i = 0; i < n; i++)
            {
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float wave = MathF.Sin(Clock * rate - i * 0.7f) * amp * (0.45f + k * 0.8f) + MathF.Sin(gaitWave - i * 0.6f) * 5f * m;
                float swing = (p.TailSwing + p.Bend * TailBendSign * 1.3f) * (i == 0 ? 0.55f : 0.2f);
                float curl = p.TailCurl * TailCurlDeg * (0.35f + k);
                float lift = lift0 * (i == 0 ? 1f : TailSpread) + TailTipCurl * k * k - p.TailCurl * (i == 0 ? 30f : 16f);   // quấn: hạ đuôi sát đất rồi vòng sang bên
                Rig.Local[Tail[i]] = Axis(_tailLat[i], wave + swing + curl) * Axis(Vector3.UnitX, lift);
            }
            ShareTailRoot();
        }

        /// <summary>Model 3D: giữ <see cref="CreatureMotion.TailRootShare"/> góc ở gốc đuôi, phần còn lại dồn sang đốt kế (hướng đuôi gần như cũ).</summary>
        private void ShareTailRoot()
        {
            if (Tail.Length < 2 || TailRootShare >= 0.999f) return;
            Quaternion q0 = Rig.Local[Tail[0]];
            Quaternion keep = Slerp(Quaternion.Identity, q0, Clamp01(TailRootShare));
            Rig.Local[Tail[0]] = keep;
            Rig.Local[Tail[1]] = Inv(keep) * q0 * Rig.Local[Tail[1]];
        }

        /// <summary>Dấu của TailSwing để chóp đuôi vòng về phía đầu khi cong thân sang trái (+Bend). Kiểm bằng MotionTests.</summary>
        protected const float TailBendSign = -1f;

        /// <summary>Phần riêng (cánh rồng...).</summary>
        protected virtual void SolveExtra(float dt, float m, ref MotionPose p)
        {
        }

        /// <summary>Chiều dài chân trước — để dời bàn chân theo cỡ con thú.</summary>
        protected float L => FrontLen;
    }
}
