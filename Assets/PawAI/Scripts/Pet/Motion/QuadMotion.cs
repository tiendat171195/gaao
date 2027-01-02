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
    public abstract partial class QuadMotion : CreatureMotion
    {
        protected struct Leg
        {
            public int Upper, Mid, End, Foot;   // Foot ≥ 0: khớp cuối của IK là cổ chân (End), bàn chân (Foot) nối sau — chân sau họ mèo
            public bool Front;
            public float Side;                  // −1 trái, +1 phải
            public Vector3 Home;                // chỗ bàn chân lúc đứng (toạ độ model)
            public float Reach;                 // bàn chân thò ra khỏi khớp (0 = chưa đo)
            public Vector3 EndToFoot;           // cổ chân → bàn chân lúc nghỉ
            public float Len;                   // tổng chiều dài chân
            public string Fold;                 // nhóm da nếp nối chân với thân (GroundSkin)
        }

        protected const int FL = 0, FR = 1, BL = 2, BR = 3;
        protected readonly Leg[] Legs = new Leg[4];
        protected readonly int Body, Waist, Chest, Neck, NeckMid, Head, Jaw, EarL, EarR;
        protected readonly List<int> Heads = new List<int>(), Necks = new List<int>(), NeckMids = new List<int>(), Jaws = new List<int>();
        protected readonly int[] Tail;
        private readonly Vector3[] _tailLat;
        protected readonly float HipH, LegH, FrontLen, BackLen, NeckLen, TorsoLen;
        protected readonly float CrouchDrop;
        protected float LieDrop, SitDrop;
        protected float SitPitch;

        // ---- nhịp bước
        protected float Gait, Run;
        protected float GBob, GPitch, GRoll, GYaw, GFlex, GLeap;
        private float _hz = 1f, _v, _trot, _pair;

        // dáng dẻo (Supple): góc thêm của hông / eo / ngực so với khớp trước nó, độ
        private Vector3 _flowHip, _flowWaist, _flowChest;
        private float _flowX, _stand;

        /// <summary>Số bước mỗi giây đang dùng (test / công cụ đo đọc).</summary>
        public float StepHz => _hz;

        /// <summary>Chân dài cỡ này (m, cỡ gốc) thì chuyển sang chạy đúng ở RunFrom..RunTo; ngắn hơn thì sớm hơn.</summary>
        private const float LegRef = 0.19f;

        // ---- thông số theo loài (lớp con đặt)
        protected float WalkHz = 1.6f, RunHz = 3f, RunFrom = 1.4f, RunTo = 3.2f, Stab = 0.75f, HeadBase;
        protected float MaxStride = 0.75f, RearPitch = 38f, ArchDeg = 14f;
        protected float[] WalkOff = { 0.25f, 0.75f, 0f, 0.5f };   // FL, FR, BL, BR: đi bộ 4 nhịp (sau trái → trước trái → sau phải → trước phải)
        private static readonly float[] TrotOff = { 0.5f, 1f, 0f, 0.5f };   // lon ton: chân chéo đi cùng nhau (trước phải + sau trái, trước trái + sau phải)
        protected float[] RunOff = { 0f, 0.06f, 0.5f, 0.56f };    // chạy nảy (mèo): 2 chân trước gần cùng lúc, 2 chân sau nửa nhịp sau
        protected float TailRate = 2.4f, TailAmp = 6f, TailBaseLift, TailSpread = 0.35f, TailCurlDeg = 34f, TailTipCurl;
        protected float NeckShare = 0.4f;

        // ---- 24/12: chân bám đất thật, đuôi có trọng lượng
        private readonly PawSteps _steps = new PawSteps();
        private readonly Vector3[] _home = new Vector3[4];
        private readonly float[] _phase = new float[4];
        private readonly TailChain _chain;
        private readonly int _tailTip;
        private readonly float[] _airLeg = new float[4];
        private float _duty = 0.64f, _air, _roll, _earYaw, _earPitch, _earYawV, _earPitchV;
        private Vector3 _headWas, _headVel;
        private bool _headReady;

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
                var l = new Leg { Upper = Rig[names[i]], Mid = Rig[SpeciesBones.Lower(names[i])], Front = i < 2, Side = i % 2 == 0 ? -1f : 1f, Fold = GroundSkin.Fold(names[i]) };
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

            _tailTip = tip;
            if (Tail.Length >= 3) _chain = new TailChain(Rig, Tail, tip);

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
            for (int i = 0; i < 4; i++) Legs[i].Reach = 0f;
            SitPitch = SolveSitPitch();
            if (Fit != null) SeatHaunch();
        }

        protected override bool HasWeight => true;

        /// <summary>Đã chia góc đầu sang cổ ngay trong SolveHead (để đo được chỗ đầu thật sự nằm mà không cho chìm đất).</summary>
        public override float NeckShareLeft => 0f;

        /// <summary>Đi dạo xoay vừa phải (thấy rõ đầu dẫn, thân cong theo); chạy / ra đòn thì xoay gấp.</summary>
        protected override float TurnSpeed => Attacking || GuardK > 0.1f || Jump.On ? 900f :   // đang bật nhảy: xoay người trên không, đáp xuống là đã đúng hướng
            Lerp(330f, 620f, Clamp01(Speed / 3f));

        protected override void OnFit()
        {
            if (Fit != null)
            {
                LieDrop = Clamp(Fit.BellyY, 0.4f * LegH, 1.1f * LegH);
                if (_chain != null && Fit.TailRadius > 0.004f)
                {
                    _chain.Radius = Fit.TailRadius;
                    _chain.Radii = Fit.TailRadii;
                }
            }
            SitPitch = SolveSitPitch();
        }

        /// <summary>
        /// Ngồi: hông hạ tới đúng lúc da đùi / mông chạm đất (mỗi model đùi dày 1 khác), rồi tính lại góc ngửa thân. Đo 1 lần lúc có da, trên dáng ngồi thật.
        /// </summary>
        private void SeatHaunch()
        {
            Leg l = Legs[BL];
            if (Body < 0 || l.Upper < 0 || !Fit.Legs.ContainsKey(Rig.Names[l.Upper])) return;
            (Vector3 pos, Quaternion rot, Vector3 scale) = (RootPos, RootRot, RootScale);
            RootPos = new Vector3(0f, FloorY, 0f);
            RootRot = Quaternion.Identity;
            RootScale = Vector3.One;
            float lo = 0.2f * LegH, hi = 0.66f * LegH;
            for (int k = 0; k < 9; k++)
            {
                SitDrop = 0.5f * (lo + hi);
                SitPitch = SolveSitPitch();
                Rig.Reset();
                Rig.Offset[Body] = new Vector3(0f, -SitDrop, 0f);
                Rig.Local[Body] = Euler(-SitPitch, 0f, 0f);
                Rig.Fk();
                float slope = l.Foot >= 0 ? MathF.Atan2(-l.EndToFoot.Y, Math.Max(1e-4f, l.EndToFoot.Z)) / Deg : 0f;
                Quaternion heel = Euler(-(slope - 9f) * 0.9f, 0f, 0f);
                Vector3 pole = new Vector3(l.Side * 0.16f, 0.35f, 1f), foot = l.Home + new Vector3(0f, 0f, HindSit * l.Len);
                Rig.Ik2(l.Upper, l.Mid, l.End, foot - Rotate(heel, l.EndToFoot), pole, heel);
                SwingKnee(l, 0.012f);
                bool sunk = Math.Max(-LowestSkin(l.Upper), -LowestSkin(l.Mid)) > 0.014f || Lowest(Fit.Torso, 2) < -0.014f;
                if (sunk) hi = SitDrop;
                else lo = SitDrop;
            }
            Rig.Reset();
            Rig.Fk();
            (RootPos, RootRot, RootScale) = (pos, rot, scale);
        }

        /// <summary>Ngồi: bàn chân sau đưa lên trước, chân trước thu về sau bấy nhiêu lần chiều dài chân; bả vai tụt xuống cho ngực dựng cao.</summary>
        private const float HindSit = 0.28f, FrontSit = -0.2f, SitGlide = 0.16f;

        protected override float BodyCenter => HipH * 0.9f;

        protected override float PivotHeight(ref MotionPose p) =>
            Math.Max(0.02f, BodyCenter - Clamp01(p.Lie) * LieDrop - Clamp01(p.Sit) * SitDrop * 0.5f - Clamp01(p.Crouch) * CrouchDrop * 0.5f);

        /// <summary>Góc ngửa thân khi ngồi sao cho vai vẫn ở độ cao lúc đứng (2 chân trước thẳng, vẫn chạm đất).</summary>
        private float SolveSitPitch()
        {
            if (Body < 0 || Legs[FL].Upper < 0) return 30f;
            Vector3 h = Rig.Rest[Body], s = Rig.Rest[Legs[FL].Upper];
            Vector3 rel = s - h;
            float want = s.Y + SitGlide * Legs[FL].Len * 0.95f, best = 30f, err = float.MaxValue;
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
                    float c = Hold(t, 0.28f, 0.8f);   // cùng nhịp với cú lắc mông ở CreatureMotion
                    float step = MathF.Sin(t * 27f);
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
                case PetEmote.SwipeLeft:   // cào nhanh lúc săn: móng quét qua quái đúng mốc SwipeMotion.Contact
                {
                    const float hit = SwipeMotion.Contact;
                    float q = t < hit ? 0.62f * Smooth(0.14f, hit, t) : 0.62f + 0.38f * Smooth(hit, hit + 0.18f, t);
                    Claw(PawLeft ? -1f : 1f, Claws % 3, Smooth(0f, 0.18f, t), q, 1f - Smooth(0.52f, 1f, t), 0.85f, ref p);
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
            }
        }

        /// <summary>
        /// Nằm chơi: ngực xuống trước, hông theo sau; vai lăn trước kéo hông lăn theo (thân vặn như vắt khăn chứ không lật nguyên khối); ngửa rồi thì
        /// 4 chân buông lỏng, khua chậm so le như đạp xe, thân uốn qua uốn lại, đầu nghiêng ngó; lăn về cũng vai trước hông sau rồi chống chân trước dậy.
        /// </summary>
        protected override void LoungePose(LoungeMove l, ref MotionPose p)
        {
            float d = l.Down, o = l.Over, half = Bell(d);
            p.Lie += d;
            p.BodyPitch += 16f * l.Sink;
            p.HeadPitch += 7f * half;
            float t = l.Play, on = Smooth(0.5f, 1f, o);
            if (l.OnSide)   // nằm vật ra: đổ hẳn sang 1 bên, duỗi 4 chân, đầu gục, mắt lim dim
            {
                p.Side -= o;
                p.Twist -= 45f * l.Lead;
                p.HeadPitch += 10f * o;
                p.EarBack += 0.5f * o;
                p.TailCurl += 0.4f * o;
                p.TailSwing += 7f * MathF.Sin(t * 0.9f) * on;
                Doze(0.7f * o);
                return;
            }
            p.Belly += o;
            p.Limp = Math.Max(p.Limp, o);
            p.Twist += 70f * l.Lead + 6f * MathF.Sin(t * 1.35f) * on;
            p.Bend += 14f * MathF.Sin(t * 0.95f) * on;   // uốn cong qua trái, qua phải: cọ lưng xuống cỏ
            p.HeadRoll -= (24f - 7f * MathF.Sin(t * 0.8f)) * o;
            p.HeadYaw += 9f * MathF.Sin(t * 0.6f + 0.4f) * on;
            p.HeadPitch -= 8f * o;
            p.EarBack += 0.15f * o;
            p.TailCurl += 0.25f * o;
            p.TailSwing += 16f * MathF.Sin(t * 1.1f) * on;
            float beat = t * 2.5f, much = on * (0.62f + 0.38f * MathF.Sin(t * 0.7f + 0.5f));   // lúc khua hăng, lúc chỉ đung đưa
            float wide = Clamp(LegRef / Math.Max(0.05f, 0.5f * (FrontLen + BackLen)), 1f, 1.35f);   // chân ngắn thì khua rộng hơn, không thì chẳng thấy động đậy
            much *= wide;
            p.PawFL += Pedal(beat, 0.14f, 0.22f) * (FrontLen * much);
            p.PawFR += Pedal(beat + Pi * 0.92f, 0.14f, 0.22f) * (FrontLen * much);
            p.PawBL += Pedal(beat + Pi * 1.25f, 0.11f, 0.19f) * (BackLen * much);
            p.PawBR += Pedal(beat + Pi * 0.3f, 0.11f, 0.19f) * (BackLen * much);
        }

        /// <summary>1 vòng đạp: bàn chân đi theo hình bầu dục dọc thân.</summary>
        private static Vector3 Pedal(float a, float high, float far) => new Vector3(0f, high * MathF.Sin(a), far * MathF.Cos(a));

        protected override void Locomotion(float dt, float m, ref MotionPose p)
        {
            _v = Speed / Math.Max(0.3f, Scale);
            // 25/12: chân càng ngắn càng chuyển sang chạy nảy sớm. Bé con chân 10 cm mà vẫn "đi bộ" ở 1,25 m/s thì phải guồng 5 bước / giây: cả thân run lẩy bẩy
            float legLen = Math.Max(0.05f, 0.5f * (FrontLen + BackLen));
            float runGoal = m > 0.05f ? Smooth(RunFrom, RunTo, _v * Clamp(LegRef / legLen, 0.85f, 1.9f)) : 0f;
            Run = Damp(Run, runGoal, 3f, dt);
// lon ton (2 chân chéo nhau cùng bước, giữa đi và chạy): đổi dáng theo tốc độ so với căn của chiều dài chân, như thú thật
            _trot = Damp(_trot, m > 0.05f ? Smooth(0.6f, 0.95f, _v * MathF.Sqrt(Clamp(LegRef / legLen, 0.7f, 2.2f))) : 0f, 3f, dt);
            // dáng dẻo: đi thong thả thì 4 chân lần lượt chạm đất (đi nước kiệu êm như mèo thật), nhanh hẳn mới 2 chân chéo nhau cùng nhịp như lính đi đều
            float quick = m > 0.05f ? Smooth(1.35f, 2.1f, _v * MathF.Sqrt(Clamp(LegRef / legLen, 0.7f, 2.2f))) : 0f;
            _pair = Damp(_pair, _trot * Lerp(1f, Lerp(0.4f, 1f, quick), Clamp01(Supple)), 4f, dt);
            // 26/12 (Dat: "di chuyển chân hơi nhanh, nhất là khi bé còn nhỏ"): sải dài ra chứ không guồng. Lon ton và chạy có lúc cả 4 chân rời đất nên 1 bước
            // đi được xa hơn tầm với của chân; bé con chân 10 cm trước đây 3,7 bước / giây lúc đi, gần 8 lúc chạy
            _duty = Lerp(Lerp(Lerp(0.64f, 0.56f, Smooth(2.5f, 6f, _v / legLen)), 0.48f, _trot), 0.32f, Run);
            float natural = Lerp(WalkHz, RunHz, Run) * (0.6f + 0.4f * m) * (1f - 0.3f * Clamp01(Prowl));
            _hz = Math.Max(natural, _v * _duty / (Lerp(Lerp(1.2f, 1.36f, _trot), 1.6f, Run) * legLen));   // bàn chân không trượt: quãng chạm đất vừa đúng tầm với
            if (TurnLed) _hz = Math.Max(_hz, MathF.Abs(Track.YawRate) * _duty / 62f);   // xoay vòng nhỏ: mỗi bước chỉ xoay được bấy nhiêu, không thì bàn chân vặn ngược ra sau
            if (m > 0.01f) Gait += dt * _hz;
            float ph = Gait * Tau;
            float walk = m * (1f - Run), run = m * Run, jog = walk * _trot;
            // 25/12 (Dat: "rung rung khá nhiều khi đi dạo"): bước càng dày thì thân nhấp nhô càng ít, như thú thật — nhún 2 lần mỗi bước mà giữ nguyên biên độ
            // thì ở 2,3 bước / giây là thân lắc 5 lần / giây, nhìn ra run chứ không ra nhún
            float easy = 1f / (1f + MathF.Pow(_hz / 2.1f, 2f)), glide = 1.6f * easy;   // 1,3 bước / giây ≈ như cũ; 2,3 ≈ còn 0,7; 4 ≈ 0,35
            // chạy cũng vậy: 3 nhịp / giây nảy đủ, bé con chân ngắn guồng 5 nhịp / giây thì nảy còn một nửa
            float bound = run * Math.Min(1f, 1.35f / (1f + MathF.Pow(_hz / 4.2f, 3f)));
            GBob = -0.022f * LegH * walk * glide * (1f + 0.7f * jog) * (0.5f + 0.5f * MathF.Cos(2f * ph)) - 0.05f * LegH * bound * (0.5f + 0.5f * MathF.Cos(ph))
                   - LegH * (0.045f * jog + 0.05f * run);   // sải dài thì thân hạ thấp chút cho chân với tới đất
            GLeap = 0.12f * LegH * bound * Math.Max(0f, MathF.Sin(ph - 0.5f));
            GFlex = 16f * bound * MathF.Sin(ph);
            GPitch = 0.9f * walk * glide * MathF.Sin(2f * ph) + 5f * bound * MathF.Sin(ph + 1.2f);
            GRoll = 2.3f * walk * glide * (1f - 0.5f * jog) * MathF.Sin(ph);
            GYaw = 3.6f * walk * glide * (1f - 0.4f * jog) * MathF.Sin(ph);
            Flow(dt, m, walk, run, bound, ph, ref p);
            p.Leap += GLeap;
            p.TailWag += 0.25f * m;
            p.TailLift += 14f * jog;   // lon ton thì đuôi dựng
            Momentum(dt, m, ref p);
            float prowl = Clamp01(Prowl);
            if (prowl > 0f)   // đi rình: hạ thấp người, đầu vươn thấp, tai dựng, đuôi buông duỗi
            {
                p.Crouch += 0.75f * prowl;
                p.NeckReach += 0.4f * prowl;
                p.HeadPitch -= 5f * prowl;
                p.EarBack -= 0.3f * prowl;
                p.TailLift -= 20f * prowl;
            }
            if (TurnLed)   // đuổi đuôi: đuôi hạ xuống ngang tầm mắt, chóp ngoe nguẩy; đầu cúi rướn theo
            {
                float eager = Smooth(10f, 60f, MathF.Abs(BendK));
                p.TailLift -= 24f * eager;
                p.TailWag += 0.5f * eager;
                p.HeadPitch += 9f * eager;
                p.NeckReach += 0.25f * eager;
                p.Crouch += 0.2f * eager;
            }
        }

        /// <summary>
        /// Dáng dẻo (26/12, Dat: "child và teen hiện tại còn hơi cứng"): trước đây cả thân gần như 1 tấm ván (hông, lưng, ngực mỗi thứ chỉ động 1–2°), chỉ có 4
        /// chân vung. Mèo thật: chân sau bên nào bước tới thì hông bên đó xoay tới theo, vai cũng vậy nhưng lệch nhịp, nên sống lưng lượn chữ S; bên đang chống
        /// thì hông, bả vai nhô lên, bên đang nhấc thì chùng xuống; đầu gật nhẹ. Chạy thì cuộn lưng gom 4 chân rồi duỗi dài ra, vai không nhảy dựng như
        /// ngựa gỗ. Mọi thứ đi đúng theo nhịp chân và chậm (1 lượt mỗi bước) nên không thành rung.
        /// </summary>
        private void Flow(float dt, float m, float walk, float run, float bound, float ph, ref MotionPose p)
        {
            float k = Clamp01(Supple);
            _flowHip = _flowWaist = _flowChest = Vector3.Zero;
            _flowX = 0f;
            if (k <= 0f) return;
            float Leg01(int i) => (Gait + Lerp(Lerp(WalkOff[i], TrotOff[i], _pair), RunOff[i], Run)) * Tau;
            float hind = Leg01(BL), fore = Leg01(FL);
            float slow = k * walk * 1.3f / (1f + MathF.Pow(_hz / 2.6f, 2f)), happy = Clamp01(Mood.Bounce) * (1f - Clamp01(Mood.Slump));
            float twice = slow * 1.5f / (1f + MathF.Pow(_hz / 1.5f, 3f));   // phần nhún 2 lần mỗi bước: chân bước dày thì gần như tắt, không thì thành rung
            GRoll *= 1f - k;
            GYaw *= 1f - k;
            float a = Body >= 0 && Waist >= 0 ? MathF.Abs(Rig.Rest[Waist].Z - Rig.Rest[Body].Z) : 0f, b = Chest >= 0 && Waist >= 0 ? MathF.Abs(Rig.Rest[Chest].Z - Rig.Rest[Waist].Z) : 1f;
            // hông xoay theo chân sau, eo cong ngược lại cho ngực vẫn đi thẳng đường, ngực xoay theo chân trước
            float hipYaw = 5.2f * slow * MathF.Cos(hind), chestYaw = 5f * slow * MathF.Cos(fore), waistYaw = -hipYaw * Math.Min(1.1f, a / Math.Max(0.02f, b));
            float hipRoll = -3.6f * slow * MathF.Sin(hind), chestRoll = -3.8f * slow * MathF.Sin(fore), waistRoll = 0.5f * (hipRoll + chestRoll);
            _flowX = -0.035f * LegH * slow * MathF.Sin(hind);
            GBob -= 0.06f * LegH * k * m;   // đi hơi chùng gối: chân luôn còn chỗ duỗi
            float bob = (0.35f + 0.9f * happy) * twice;   // vui thì nhún nhảy hơn, vẫn đúng nhịp chân
            GBob -= 0.022f * LegH * bob * (0.5f + 0.5f * MathF.Cos(2f * ph));
            GPitch += 0.8f * twice * MathF.Sin(2f * ph + 0.4f);
            p.HeadPitch += 1.7f * twice * MathF.Sin(2f * ph + 1.3f);
            p.HeadRoll += 2f * slow * MathF.Sin(ph + 0.5f);
            p.HeadYaw += 0.3f * chestYaw;
            p.TailSwing -= 5f * slow * MathF.Cos(hind);

            // chạy: gom (cong lưng, chân sau với tới trước) lúc cả 4 chân trên không sau khi 2 chân trước rời đất, duỗi dài sau khi 2 chân sau đạp
            float gather = k * bound * MathF.Cos((Gait - 0.41f) * Tau);
            GFlex *= 1f - k;
            GPitch = Lerp(GPitch, 0.35f * GPitch, k * run);
            GBob += k * GLeap * 0.5f;   // nhấc thân lên nhưng 4 bàn chân vẫn đi theo vòng bước của chúng, không bị kéo theo thân
            GLeap *= 1f - k;
            p.TailLift += 7f * gather;

            // đứng yên: dồn trọng tâm từ từ từ chân này sang chân kia, không đứng trơ
            bool idle = m < 0.05f && !Busy && !Sleep && SleepBlend < 0.05f && ActT < 0f && !Jump.On && SitK < 0.05f && Lounge.Down < 0.02f && MathF.Abs(BendK) < 3f && !Bathing && Hover < 0.02f;
            _stand = Damp(_stand, idle ? k : 0f, idle ? 1.4f : 6f, dt);
            float ease = MathF.Sin(Clock * 0.62f) * 0.7f + MathF.Sin(Clock * 0.27f + 1.1f) * 0.5f, late = MathF.Sin(Clock * 0.62f - 0.7f) * 0.7f + MathF.Sin(Clock * 0.27f + 0.8f) * 0.5f;
            _flowX += 0.085f * LegH * _stand * ease;
            hipRoll += 2.4f * _stand * ease;
            chestRoll -= 1.1f * _stand * late;
            hipYaw += 1.8f * _stand * late;
            waistYaw -= 1.4f * _stand * late;
            p.HeadRoll += 1.6f * _stand * late;

            // cuộn lưng: khung chậu ngửa ra trước, eo và ngực gập xuống, sao cho vai vẫn đi ngang (vai nhô lên thụp xuống = ngựa gỗ)
            float dome = 7f * gather, dip = b > 0.02f ? dome * a / b : 0f, wave = 1.5f * twice * MathF.Sin(2f * ph + 1.9f);
            _flowHip = new Vector3(-dome, hipYaw, hipRoll);
            _flowWaist = new Vector3(dome + dip + wave, waistYaw - hipYaw, waistRoll - hipRoll);
            _flowChest = new Vector3(6f * gather - dip - wave, chestYaw - waistYaw, chestRoll - waistRoll);
        }

        /// <summary>
        /// 1 nhát cào (24/12): móng đi theo cung tròn quanh khớp vai ở PHÍA TRƯỚC ngực, cả thân vào đòn — lấy đà thì vặn mình mở vai, dồn trọng lượng
        /// về chân sau; bung ra thì vai lao tới, lưng vặn ngược lại, chân kia ghì đất, móng quét quá đà rồi mới thu về.
        /// side −1 trái / +1 phải; style 0 móc ngang, 1 bổ từ trên xuống, 2 móc ngược từ dưới lên; wind 0..1 mức lấy đà; q 0..1 vị trí trên đường cào
        /// (0,62 = chạm đích); on 0..1 còn trong đòn (về 0 lúc thu); power = độ mạnh của cả thân.
        /// </summary>
        protected void Claw(float side, int style, float wind, float q, float on, float power, ref MotionPose p)
        {
            on = Clamp01(on);
            float k = Clamp01(wind) * Smooth(on);
            if (k <= 0f) return;
            Vector3 w, c, e, tw, tc;   // chỗ giơ lên, chỗ chạm, chỗ hết đà (vai = gốc, X ra ngoài, đơn vị = chiều dài chân); hướng bàn chân lúc giơ / lúc chạm
            switch (style)
            {
                case 1:   // bổ dọc: tay gập khuỷu giơ ngang mặt (duỗi thẳng đứng quá đầu thì vai quay 135°, da nách kéo dài như ruy băng) rồi giáng xuống
                    w = new Vector3(0.4f, 0.52f, 0.44f);
                    c = new Vector3(0.12f, 0.16f, 0.98f);
                    e = new Vector3(-0.12f, -0.72f, 0.66f);
                    tw = new Vector3(-75f, 0f, -14f);
                    tc = new Vector3(18f, -8f, -10f);
                    break;
                case 2:   // móc ngược: hạ tay thấp ra sau rồi hất vòng lên
                    w = new Vector3(0.5f, -0.72f, -0.2f);
                    c = new Vector3(0.2f, -0.1f, 0.97f);
                    e = new Vector3(-0.3f, 0.74f, 0.62f);
                    tw = new Vector3(48f, 10f, -40f);
                    tc = new Vector3(-42f, -20f, -60f);
                    break;
                default:  // móc ngang: vung từ ngoài vào trong
                    w = new Vector3(0.66f, 0.26f, 0.4f);
                    c = new Vector3(0.16f, 0.1f, 0.98f);
                    e = new Vector3(-0.72f, -0.28f, 0.62f);
                    tw = new Vector3(-42f, 40f, -46f);
                    tc = new Vector3(4f, -30f, -58f);
                    break;
            }
            float a = Clamp01(q / 0.62f), b = Clamp01((q - 0.62f) / 0.38f);
            Vector3 paw = b > 0f ? Arc(c, e, b) : Arc(w, c, a);
            Vector3 turn = Vector3.Lerp(tw, tc, Smooth(a));
            paw = new Vector3(paw.X * side, paw.Y, paw.Z) * L;
            turn = new Vector3(turn.X, turn.Y * side, turn.Z * side);
            if (side > 0f)
            {
                p.AimFR = paw;
                p.PawTurnFR = turn;
                p.AimFRk = Math.Max(p.AimFRk, k);
                p.LiftFR = Math.Max(p.LiftFR, k);
                p.PawFL += new Vector3(-0.14f, 0f, 0.1f) * L * k;   // chân kia choãi ra ghì đất
            }
            else
            {
                p.AimFL = paw;
                p.PawTurnFL = turn;
                p.AimFLk = Math.Max(p.AimFLk, k);
                p.LiftFL = Math.Max(p.LiftFL, k);
                p.PawFR += new Vector3(0.14f, 0f, 0.1f) * L * k;
            }
            float open = k * (1f - Smooth(0f, 0.55f, q)) * power, hit = k * Smooth(0.12f, 0.62f, q) * power, past = k * b * power;
            float rise = style == 1 ? 0.6f : style == 2 ? 0f : 0.1f;
            p.Bend += side * (-24f * open + 26f * hit + 10f * past) * (style == 1 ? 0.55f : 1f);
            p.BodyRoll += side * (9f * open - 7f * hit - 4f * past);
            p.BodyPitch += (style == 2 ? 9f : style == 1 ? -3f : -9f) * open + (style == 1 ? 11f : style == 2 ? -6f : 3f) * hit;
            p.Rear += rise * open + (style == 1 ? 0.16f : style == 2 ? 0.4f : 0f) * hit;
            p.Crouch += (style == 2 ? 0.42f : 0.16f) * open + (style == 1 ? 0.24f : 0.05f) * past;
            p.Shift += new Vector3(-side * 0.1f * (open + 0.5f * hit), 0f, -0.16f * open + 0.26f * hit) * L;
            p.HeadYaw += side * (6f * open - 14f * hit - 6f * past);
            p.HeadRoll += side * (-6f * open + 9f * hit);
            p.HeadPitch += (style == 1 ? -14f : 4f) * open + (style == 2 ? -8f : 8f) * hit;
            p.NeckReach += -0.2f * open + 0.3f * hit;
            p.EarBack += 0.55f * open + 0.85f * hit;
            p.Jaw += 8f * open + 22f * hit * (1f - 0.6f * b);
            p.TailSwing += side * (22f * open - 34f * hit);   // đuôi văng ngược để giữ thăng bằng
            p.TailLift += 12f * hit;
            p.PawBL += new Vector3(0f, 0f, -0.1f) * BackLen * hit;
            p.PawBR += new Vector3(0f, 0f, -0.1f) * BackLen * hit;
        }

        /// <summary>Đi từ a tới b theo cung quanh gốc (khớp vai): hướng quay đều, chiều dài đổi dần — móng không cắt ngang qua vai.</summary>
        private static Vector3 Arc(Vector3 a, Vector3 b, float t)
        {
            float la = a.Length(), lb = b.Length();
            Vector3 d = Rotate(Slerp(Quaternion.Identity, FromTo(a, b), t), a / la);
            return d * Lerp(la, lb, t);
        }

        private float _lead;

        /// <summary>
        /// Đà của thân: xoay thì ngực quay vào trước, hông theo sau (lưng cong chữ C), đuôi quét ngược để giữ thăng bằng; chạy vào cua thì nghiêng
        /// người vào trong; tăng tốc thì chúi hông đạp, phanh gấp thì chổng mông, 2 chân trước ghì lại.
        /// </summary>
        private void Momentum(float dt, float m, ref MotionPose p)
        {
            float awake = 1f - SleepBlend;
            _lead = Track.Jumped ? 0f : Damp(_lead, Clamp(Track.Lag * 0.5f + Track.YawRate * 0.055f, -46f, 46f) * awake, 11f, dt);   // hướng đích đổi ngay: đầu ngoái vào dần, không bật
            p.Bend -= _lead;
            p.TailSwing += Clamp(Track.YawRate * 0.03f, -16f, 16f) * awake;
            float speed = Track.LocalVelocity.Z;
            if (!Track.Placed) return;
            float lean = Clamp(MathF.Atan(speed * Track.YawRate * Deg / 9.8f) / Deg * 0.9f, -15f, 15f);
            p.BodyRoll -= lean * awake;
            float acc = Clamp(Track.LocalAccel.Z, -14f, 14f);
            p.BodyPitch -= acc * 0.55f * awake;
            p.Shift += new Vector3(0f, 0f, Clamp(acc * 0.002f, -0.03f, 0.03f)) * awake;
            p.Crouch += 0.02f * MathF.Abs(acc) * awake;
            p.EarBack += Clamp01((Track.Velocity.Length() - 2.2f) / 2f) * 0.55f * m;   // chạy nhanh: tai ép ra sau vì gió
        }

        // ================================================================ dựng xương

        protected override void Solve(float dt, float m, ref MotionPose p)
        {
            float rear = Clamp01(p.Rear), sit = Clamp01(p.Sit) * (1f - Clamp01(p.Lie)), lie = Clamp01(p.Lie), crouch = Clamp01(p.Crouch);
            float curl = Clamp(p.Curl, -1f, 1f), side = Clamp(p.Side, -1f, 1f);
            float bend = Clamp(p.Bend - 86f * curl, -118f, 118f);   // cuộn tròn: cong về phía curl
            float air = Smooth(0.008f, 0.05f, Loft / Math.Max(0.2f, Scale));
            if (Jump.On)   // cú nhảy biết trước lúc chạm đất: chân về đúng chỗ đáp TRƯỚC khi chạm, chạm rồi không trượt nữa
            {
                float front = AirOf(true), back = AirOf(false);
                _airLeg[FL] = _airLeg[FR] = front;
                _airLeg[BL] = _airLeg[BR] = back;
                _air = Math.Max(front, back);
            }
            else
            {
                _air = Damp(_air, air, 30f, dt);   // rời đất / chạm đất: chân nối từ dáng bay sang chỗ đặt trong vài khung, không bật
                for (int i = 0; i < 4; i++) _airLeg[i] = _air;
            }
            _roll = Smooth(14f, 45f, MathF.Abs(p.RollSide));
            if (Body >= 0)
            {
                float drop = p.Drop + GBob - crouch * CrouchDrop - sit * SitDrop - lie * LieDrop;
                float pitch = p.BodyPitch + GPitch - rear * RearPitch - sit * SitPitch + crouch * 3f;
                Rig.Offset[Body] = new Vector3(p.Shift.X + _flowX, drop + p.Shift.Y, p.Shift.Z);
                if (p.Wiggle != 0f && Chest >= 0)   // lắc mông: ngực và đầu đứng yên ngắm mồi, chỉ hông đánh qua đánh lại
                {
                    Vector3 arm = Rig.Rest[Chest] - Rig.Rest[Body];
                    Rig.Offset[Body] += arm - Rotate(Euler(0f, p.Wiggle, 0f), arm);
                }
                Rig.Local[Body] = Euler(pitch + _flowHip.X, p.BodyYaw + p.Wiggle + GYaw * 0.4f + bend * 0.35f + _flowHip.Y, p.BodyRoll + GRoll + _flowHip.Z);
            }
            float arch = Clamp(p.Arch, -1f, 1f) * ArchDeg;
            // cong chữ C (đuổi đuôi): hông quay ra (đuôi văng về phía bụng cong), eo + ngực quay vào — đầu và đuôi chụm về 1 bên
            // nằm nghiêng: ngực đổ ít hơn hông, đầu gần như ngóc lên
            if (Waist >= 0) Rig.Local[Waist] = Euler(-arch - GFlex * 0.5f + _flowWaist.X, GYaw * 0.6f - bend * 0.5f + _flowWaist.Y, 10f * side + 0.5f * p.Twist + _flowWaist.Z);
            if (Chest >= 0) Rig.Local[Chest] = Euler(arch * 1.3f - GFlex * 0.5f + crouch * 4f + sit * SitPitch * 0.25f + 13f * Clamp01(p.Chin) * (1f - MathF.Abs(side)) + _flowChest.X, -GYaw * 0.5f - bend * 0.5f - p.Wiggle + _flowChest.Y, -GRoll * 0.5f + 12f * side + 0.5f * p.Twist + _flowChest.Z);
            Rig.Fk();
            Ground(lie, sit, ref p);
            Feet(dt, m, bend, ref p);
            for (int i = 0; i < 4; i++) SolveLeg(i, m, lie, sit, ref p);
            SolveHead(ref p);
            SteadyHead(dt, m, ref p);
            if (Fit != null) RestHead(dt, ref p);
            SolveFace(dt, ref p);
            SolveTail(m, ref p);
            SolveExtra(dt, m, ref p);
        }

        /// <summary>
        /// Chân rời khỏi dáng đứng bao nhiêu trong cú nhảy (0 = đặt đúng chỗ dưới thân, 1 = theo dáng bay): 2 chân trước nhấc trước và đón đất trước,
        /// 2 chân sau đạp sau cùng rồi đáp sau 1 nhịp ngắn.
        /// </summary>
        private float AirOf(bool front)
        {
            float u = Jump.U;
            if (Jump.Kind == JumpKind.Bounce)   // 2 nhịp: giữa chừng chạm đất 1 lần
            {
                float x = u < 0.5f ? 2f * u : 2f * u - 1f;
                return u >= 1f ? 0f : Smooth(0f, 0.25f, x) * (1f - (front ? Smooth(0.6f, 0.96f, x) : Smooth(0.68f, 1f, x)));
            }
            return front ? Smooth(0f, 0.15f, u) * (1f - Smooth(0.56f, 0.97f, u)) : Smooth(0.03f, 0.2f, u) * (1f - Smooth(0.7f, 1.1f, u));
        }

        // ---------------------------------------------------------------- da chạm đất

        /// <summary>Hướng lên trời trong toạ độ model (cả thân có thể đang lăn).</summary>
        private Vector3 Up => Rotate(Inv(RootRot), Vector3.UnitY);

        /// <summary>Điểm của model cao hơn mặt đất dưới chân bao nhiêu (m cỡ gốc).</summary>
        private float Height(Vector3 model) => (RootPos.Y - FloorY + Rotate(RootRot, model * RootScale * Scale).Y) / Math.Max(1e-4f, Scale);

        /// <summary>Điểm thấp nhất; part 1 = chỉ ngực, 2 = chỉ hông + eo, 3 = thân không kể cổ, 4 = chỉ cổ, 0 = tất cả.</summary>
        private float Lowest(List<BodyFit.Point> points, int part = 0)
        {
            float low = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                int b = Rig[points[i].Bone];
                if (b < 0 || (part == 1 && b != Chest) || (part == 2 && b != Body && b != Waist) || (part == 3 && b == Neck) || (part == 4 && b != Neck)) continue;
                low = Math.Min(low, Height(Rig.WorldPos[b] + Rotate(Rig.WorldRot[b], points[i].At - Rig.Rest[b])));
            }
            return low;
        }

        /// <summary>
        /// Có số đo da thật: đang nằm / ngồi thì hạ thân tới đúng lúc da chạm đất (ép nhẹ cho thịt bẹp), dáng nào cũng không lún xuống đất.
        /// </summary>
        private void Ground(float lie, float sit, ref MotionPose p)
        {
            if (Fit == null || Body < 0) return;
            float level = 1f - Smooth(0f, 0.7f, _roll);
            if (lie > 0f && Chest >= 0 && level > 0f)   // ngực và mông cùng chạm đất (bé con mông xệ, ngực cao): chúi thân cho phẳng
            {
                float tilt = MathF.Atan((Lowest(Fit.Torso, 1) - Lowest(Fit.Torso, 2)) / Math.Max(0.05f, TorsoLen)) / Deg;
                Rig.Local[Body] = Quaternion.Normalize(Rig.Local[Body] * Euler(Clamp(tilt, -14f, 24f) * lie * level, 0f, 0f));
                Rig.Fk();
            }
            float low = Lowest(Fit.Torso, 3);   // cổ gập theo đầu ở RestHead, chưa tính ở đây; chân chưa gập nên da nách, háng để Rise đo lại
            if (low > 1e6f) return;
            float want = -Press * Math.Max(lie, sit);
            float rest = lie * (1f - _air);   // ngồi thì SeatHaunch đã đo sẵn độ hạ, kéo thêm là đùi lún
            float d = want - low;
            if (d < 0f) d *= rest;   // còn hở: chỉ hạ khi đang nằm
            if (Math.Abs(d) < 1e-5f) return;
            Rig.Offset[Body] += Up * d;
            Rig.Fk();
        }

        /// <summary>Nằm xuống thì thịt bẹp bấy nhiêu (m): thân hạ thêm chừng đó, da bụng được đẩy ngược lên chừng đó nên vẫn nằm trên mặt đất.</summary>
        private float Press => 0.003f + 0.005f * Flab;

        /// <summary>Mặt đất nhìn từ toạ độ model: độ cao của điểm m = dot(m, up) + base0.</summary>
        private void GroundPlane(out Vector3 up, out float base0)
        {
            up = Up * RootScale;
            base0 = (RootPos.Y - FloorY) / Math.Max(1e-4f, Scale);
        }

        /// <summary>Nếp da nách, háng bẹp được chừng này (m) khi thân nằm đè lên.</summary>
        private const float FoldGive = 0.02f;

        /// <summary>Nếp da nối chân với thân (nách, háng, khuỷu): chỗ thấp nhất.</summary>
        private float FoldLow(Leg l, out Vector3 at)
        {
            at = Vector3.Zero;
            if (l.Upper < 0) return float.MaxValue;
            GroundPlane(out Vector3 up, out float h0);
            return Fit.Skin.Lowest(Rig, l.Fold, up, h0, out at);
        }

        private float SkinLow(int bone, out Vector3 at)
        {
            GroundPlane(out Vector3 up, out float h0);
            return Fit.Skin.Lowest(Rig, Rig.Names[bone], up, h0, out at);
        }

        /// <summary>Chỗ thấp nhất của hông, eo, ngực (không kể cổ, nếp nách / háng).</summary>
        private float TorsoLow()
        {
            if (Fit.Skin == null) return Lowest(Fit.Torso, 3);
            float low = Math.Min(SkinLow(Body, out _), Chest >= 0 ? SkinLow(Chest, out _) : float.MaxValue);
            if (Waist >= 0) low = Math.Min(low, SkinLow(Waist, out _));
            return low;
        }

        /// <summary>Nằm thì cổ gập / ngẩng thêm nhiều nhất bấy nhiêu độ, đầu quay so với ngực nhiều nhất bấy nhiêu độ: hơn nữa là da cổ xoắn lại như vắt khăn.</summary>
        private const float NeckBendMost = 30f, NeckTurnMost = 46f;

        /// <summary>
        /// Đầu trượt được bấy nhiêu lần bán kính đầu (m = × Fit.HeadRadius). Hạ xuống đất: chúi ra trước ngực rồi mới xuống nên gáy gần như không giãn, đi được xa;
        /// nâng lên (nằm nghiêng, đầu to hơn thân) thì ít hơn.
        /// </summary>
        private const float SlideDown = 0.9f, SlideUp = 0.42f, SlideAhead = 0.5f;

        /// <summary>
        /// Đầu không chìm xuống đất; ngủ thì cằm gối lên đất / lên chân. Cổ gập 1 ít, còn lại cả đầu trượt xuống (cổ rút trong lớp lông) và mặt giữ
        /// nguyên hướng: gập cổ cho bằng tới đất thì bé con úp mặt, gáy chổng lên cao, da cổ xoắn (26/12, Dat: "hình dạng biến đổi khi ngủ").
        /// </summary>
        private void RestHead(float dt, ref MotionPose p)
        {
            if (Neck < 0 || Head < 0 || Fit.Head.Count == 0) return;
            float chin = Clamp01(p.Chin), floor = Lerp(0.006f, 0.004f + 0.55f * PawThick * (1f - Math.Abs(Clamp(p.Side, -1f, 1f))), chin);
            float d = floor - LowHead(), k = d < 0f ? chin : 1f;
            bool off = (d < 0f && chin <= 0f) || Math.Abs(d) < 0.002f;
            if (off && MathF.Abs(_nod) < 0.2f)
            {
                _nod = 0f;
                return;
            }
            Vector3 up = Up, fwd = Rotate(Rig.ParentRot(Neck), Vector3.UnitZ);   // "lên" thật, không phải lưng: nằm ngửa thì cằm mới là phía trên
            fwd -= up * Vector3.Dot(fwd, up);
            if (fwd.LengthSquared() < 1e-6f) return;
            fwd = Vector3.Normalize(fwd);
            Vector3 axis = Vector3.Cross(up, fwd);
            Quaternion neck0 = Rig.WorldRot[Neck], head0 = Rig.WorldRot[Head];
            // thiếu ít thì chỉ được gập ít: lúc lật người, chỗ thấp nhất có khi nằm ngay dưới khớp cổ, gập mấy cũng không lên → dò ra thẳng góc lớn nhất, đầu giật 1 cái
            float turnMost = Math.Min(NeckBendMost, 5f * Math.Abs(d) / Math.Max(0.02f, NeckLen + Fit.HeadRadius) / Deg);
            float a = d < 0f ? 0f : -turnMost, b = d < 0f ? turnMost : 0f;
            for (int n = 0; n < 7 && !off; n++)
            {
                float mid = 0.5f * (a + b);
                BendNeck(axis, mid, neck0, head0);
                if (LowHead() > floor) a = mid;   // còn cao: cúi thêm
                else b = mid;
            }
            _nod = Toward(_nod, off ? 0f : 0.5f * (a + b) * k, NodMost * dt);   // phần cổ chưa gập kịp thì đầu trượt bù (dưới đây) nên vẫn không chìm
            BendNeck(axis, _nod, neck0, head0);
            if (off) return;
            d = (floor - LowHead()) * k;
            if (Math.Abs(d) < 0.002f) return;
            float most = (d < 0f ? SlideDown * (1f - 0.35f * MathF.Abs(Clamp(p.Side, -1f, 1f))) : SlideUp) * Fit.HeadRadius + 0.3f * NeckLen, far = Math.Abs(d);
            d *= far > 0.7f * most ? (0.7f * most + 0.3f * most * MathF.Tanh((far - 0.7f * most) / (0.3f * most))) / far : 1f;   // chặn mềm
            Vector3 slide = up * d;
            if (d < 0f)
            {
                Vector3 face = Rotate(head0 * FaceRest, Vector3.UnitZ);   // cuộn tròn thì đầu trượt về phía mặt đang quay tới
                face -= up * Vector3.Dot(face, up);
                Vector3 way = fwd + face;
                if (way.LengthSquared() > 1e-6f) slide -= Vector3.Normalize(way) * (SlideAhead * d);
            }
            Rig.Offset[Neck] += Rotate(Inv(Rig.ParentRot(Neck)), slide);
            Rig.FkFrom(Neck);
        }

        /// <summary>Góc cổ đang gập thêm vì mặt đất (độ) và tốc độ đổi nhanh nhất (độ/giây).</summary>
        private float _nod;
        private const float NodMost = 260f;

        /// <summary>Đầu và cổ: chỗ thấp nhất (cổ được ép vào đất 1 chút).</summary>
        private float LowHead() => Math.Min(Lowest(Fit.Head), Lowest(Fit.Torso, 4) + 0.015f);

        private void BendNeck(Vector3 axis, float deg, Quaternion neck0, Quaternion head0)
        {
            Quaternion q = Axis(axis, deg);
            Rig.SetWorldRot(Neck, Quaternion.Normalize(q * neck0));
            Rig.FkFrom(Neck);
            Rig.SetWorldRot(Head, Quaternion.Normalize(Slerp(Quaternion.Identity, q, Lerp(0.25f, 0.6f, _roll)) * head0));
            Rig.FkFrom(Head);
        }

        /// <summary>Bề dày bàn chân (m).</summary>
        private float PawThick => Math.Max(0.02f, 2f * Legs[FL].Home.Y);

        // ---------------------------------------------------------------- chân

        /// <summary>Đặt 4 bàn chân: nhịp bước, bước nhỏ khi xoay tại chỗ (kết quả đổi về toạ độ model trong SolveLeg).</summary>
        private void Feet(float dt, float m, float bend, ref MotionPose p)
        {
            for (int i = 0; i < 4; i++)
            {
                if (Legs[i].Upper < 0) continue;
                // thân cong: ngực kéo 2 chân trước theo hướng ngực, hông kéo 2 chân sau
                bool front = Legs[i].Front;
                Vector3 at = Rig.Rest[front && Chest >= 0 ? Chest : Body], h = Legs[i].Home;
                float yaw = front ? -0.42f * bend : 0.3f * bend;
                Vector3 pivot = Body >= 0 ? new Vector3(0f, 0f, 0.5f * (Rig.Rest[Body].Z + at.Z)) : Vector3.Zero;
                if (!front) pivot = new Vector3(0f, 0f, at.Z);
                Vector3 r = pivot + Rotate(Euler(0f, yaw, 0f), new Vector3(h.X, 0f, h.Z) - pivot);
                _home[i] = r * Scale;
                _phase[i] = Frac(Gait + Lerp(Lerp(WalkOff[i], TrotOff[i], _pair), RunOff[i], Run));
            }
            bool go = m > 0.12f && Speed > 0.05f;
            float lie = Clamp01(p.Lie);
            bool free = _air > 0.5f || Jump.Flying || _roll > 0.3f || SwimBlend > 0.2f || Hover > 0.02f || lie > 0.85f || MathF.Abs(p.Spin) > 4f || Track.Jumped;
            float len = 0.5f * (FrontLen + BackLen) * Scale;
            Vector3 stand = Track.Ground + Rotate(Euler(0f, Track.Goal, 0f), Stand);
            _steps.StepSeconds = Lerp(0.17f, 0.22f, Clamp01(Supple));
            _steps.Step(dt, stand, Track.Yaw, Track.GroundVelocity, Track.YawRate, _home, _phase, go, _duty, _hz,
                        (0.75f + 0.35f * Run) * len, (0.2f + 0.24f * Run) * len * Lerp(0.8f, 1f, m), free, AvoidsSolids ? Solids : null, PawThick * 0.5f * Scale, lie > 0.01f ? 12f : 26f);
            _standAt = stand;
            for (int i = 0; i < 4; i++)
                if ((_steps.Planted & (1 << i)) != 0) Touch(BodyTouchKind.Step, Clamp01(Math.Max(0.12f, Speed / 3.6f)), i);
        }

        private Vector3 _standAt;

        private bool HasTailWeight => _chain != null;

        private Vector3 PawOf(int i, ref MotionPose p) => i == FL ? p.PawFL : i == FR ? p.PawFR : i == BL ? p.PawBL : p.PawBR;

        private float LiftOf(int i, ref MotionPose p) => i == FL ? p.LiftFL : i == FR ? p.LiftFR : i == BL ? p.LiftBL : p.LiftBR;

        private void SolveLeg(int i, float m, float lie, float sit, ref MotionPose p)
        {
            Leg l = Legs[i];
            if (l.Upper < 0) return;
            Vector3 paw = PawOf(i, ref p);
            float lifted = Clamp01(Math.Max(LiftOf(i, ref p), Math.Max(p.Tuck, p.Reach)));
            if (l.Front) lifted = Math.Max(lifted, Clamp01(p.Rear * 1.15f));
            float side = Clamp(p.Side, -1f, 1f), curl = MathF.Abs(Clamp(p.Curl, -1f, 1f)), loaf = Clamp01(p.Loaf);
            lifted = Math.Max(lifted, Math.Max(_airLeg[i], _roll));

            // bám đất: chỗ đặt chân trong thế giới → toạ độ model
            PawSteps.Out step = _steps.Result[i];
            Vector3 w = Rotate(Inv(Euler(0f, Track.Yaw, 0f)), step.At - _standAt) / Math.Max(1e-4f, Scale);
            float pawYaw = Clamp(BodyTrack.Wrap(step.Yaw - Track.Yaw), -40f, 40f), swing = step.Swing;
            Vector3 step0 = Jump.On ? paw * _airLeg[i] : paw;   // dáng vươn đón đất tan hết TRƯỚC khi chạm: còn thì bàn chân treo lơ lửng, khuỷu gập tịt rồi lật
            Vector3 ground = new Vector3(w.X + step0.X, l.Home.Y + w.Y + step0.Y, w.Z + step0.Z);
            ground.Z += (l.Front ? FrontSit : HindSit) * sit * l.Len;

            int par = Rig.Parent[l.Upper];
            Quaternion pw = par >= 0 ? Rig.WorldRot[par] : Quaternion.Identity;
            // bả vai / hông trượt theo bàn chân: vai mèo nhấp nhô lúc bước
            Vector3 glide = l.Home - Rig.Rest[l.Upper];
            Rig.FkBone(l.Upper);
            float ahead = Rig.WorldPos[l.Upper].Z + glide.Z;
            float loose = Clamp01(Supple), slideMost = (0.09f + 0.045f * loose) * l.Len;
            float shift = Clamp((ground.Z - ahead) * (l.Front ? 0.16f + 0.1f * loose : 0.08f + 0.04f * loose), -slideMost, slideMost) * (1f - lifted) * (1f - lie);
            Rig.Offset[l.Upper] = new Vector3(0f, (l.Front ? 0.05f + 0.035f * loose : 0.02f + 0.015f * loose) * l.Len * (1f - swing) * Clamp01(MathF.Abs(shift) / (0.05f * l.Len)) * (1f - lie) - (l.Front ? SitGlide * l.Len * sit * (1f - lifted) : 0f), shift);
            Rig.FkBone(l.Upper);
            Vector3 joint = Rig.WorldPos[l.Upper];

            float flat = 0f;   // bàn chân sau đặt cả gót xuống đất (ngồi, nằm)
            if (lie > 0f)
            {
                Vector3 yawed = Yawed(pw);
                Vector3 fwd = yawed, right = new Vector3(yawed.Z, 0f, -yawed.X);
                Vector3 at;
                if (l.Front)
                {
                    float reach = Lerp(0.6f, -0.12f, Math.Max(loaf, 0.9f * curl)), wide = Lerp(0.02f, -0.35f, loaf);
                    at = joint + fwd * (reach * l.Len) + right * (l.Side * wide * MathF.Abs(l.Home.X));
                }
                else at = joint + fwd * (0.34f * l.Len) + right * (l.Side * 0.1f * l.Len);
                at.Y = l.Home.Y * 0.85f;
                ground = Vector3.Lerp(ground, at + paw, Smooth(lie));
                pawYaw = Lerp(pawYaw, MathF.Atan2(fwd.X, fwd.Z) / Deg, lie);
            }
            if (!l.Front) flat = Math.Max(lie, 0.9f * sit);
            ground.Y = Math.Max(ground.Y, l.Home.Y * 0.8f);

            // theo thân (đã nhấc khỏi đất)
            float limp = Clamp01(p.Limp);
            Vector3 local = l.Home - Rig.Rest[l.Upper] + paw;
            if (p.Tuck > 0f) local += (l.Front ? new Vector3(0f, 0.42f, -0.1f) : new Vector3(0f, 0.42f, 0.14f)) * l.Len * p.Tuck;
            if (p.Reach > 0f) local += (l.Front ? new Vector3(0f, 0.1f, 0.8f) : new Vector3(0f, 0.15f, -0.65f)) * l.Len * p.Reach;
            if (l.Front && p.Rear > 0f) local += new Vector3(0f, 0.34f, 0.24f) * l.Len * Clamp01(p.Rear);
            if (side != 0f)   // nằm nghiêng: 4 chân duỗi ra trước bụng, 2 chân phía trên so le với 2 chân dưới
            {
                bool under = l.Side * side < 0f;   // lưng bên trái (−) → phía dưới là bên phải
                local = Vector3.Lerp(local, new Vector3(under ? -l.Side * 0.1f * l.Len : -l.Side * 0.3f * l.Len, -(under ? 0.86f : 0.72f) * l.Len,
                                                        (l.Front ? 0.42f : -0.3f) * l.Len * (under ? 0.7f : 1.15f)) + paw, MathF.Abs(side));
            }
            if (limp > 0f)   // ngửa: chân buông lỏng — khuỷu / gối gập, 2 chân trước chụm trên ngực, 2 chân sau hơi dạng
                local = Vector3.Lerp(local, (l.Front ? new Vector3(-l.Side * 0.04f, -0.6f, 0.2f) : new Vector3(l.Side * 0.16f, -0.62f, 0.12f)) * l.Len + paw, limp);
            Vector3 carried = joint + Rotate(pw, local);
            Vector3 target = Vector3.Lerp(ground, carried, lifted);

            // vươn chân theo đường đã vẽ (cào, bám mép): tính từ khớp vai, không cho xuyên ngực / mặt
            float aim = l.Front ? Clamp01(i == FL ? p.AimFLk : p.AimFRk) : 0f;
            Vector3 turn = i == FL ? p.PawTurnFL : p.PawTurnFR;
            if (aim > 0f)
            {
                Vector3 to = joint + Rotate(Euler(0f, MathF.Atan2(Yawed(pw).X, Yawed(pw).Z) / Deg, 0f), i == FL ? p.AimFL : p.AimFR);
                target = Vector3.Lerp(target, to, aim);
            }
            if (lifted > 0.05f || aim > 0f) target = KeepOut(target, l, Math.Max(lifted, aim));
            if (_roll > 0f || lifted > 0f)   // chân đang giơ / đang bay cũng không chọc xuống đất, không xuyên ghế
            {
                float h = Height(target) - l.Home.Y * 0.8f;
                if (h < 0f) target += Up * -h;
                if (Solids != null && Solids.Count > 0 && !Bathing)
                {
                    Vector3 at = ToWorld(target);
                    float r = PawReach(l) * Scale;
                    for (int k = 0; k < Solids.Count; k++)
                        if (Solids[k].Push(at, r, out Vector3 push))
                        {
                            float d = push.Length(), most = 0.5f * l.Len * Scale;
                            if (d > most) push *= most / d;
                            target += ToModelDir(push);
                            at += push;
                        }
                }
            }

            float pawPitch = (l.Front ? 38f : -22f) * swing * (1f - lie);   // bước: bàn trước cụp lại, bàn sau đạp đất
            // dáng dẻo: cuối nhịp chống, thân đã đi qua khỏi bàn chân thì gót nhấc dần lên (lăn mũi chân), không dính bẹp dưới đất rồi mới giật lên
            float roll = loose * (l.Front ? 16f : 24f) * Smooth(0.08f, 0.5f, (joint.Z - ground.Z) / l.Len) * (1f - lie) * (1f - sit) * (1f - lifted) * m;
            pawPitch += roll;
            Quaternion flatRot = Euler(pawPitch, pawYaw, 0f);
            Quaternion endRot = Slerp(flatRot, pw, Math.Max(lifted, aim));
            if (aim > 0f) endRot = Slerp(endRot, Quaternion.Normalize(Euler(0f, MathF.Atan2(Yawed(pw).X, Yawed(pw).Z) / Deg, 0f) * Euler(turn.X, turn.Y, turn.Z)), aim);
            float droop = 0f;   // cổ chân cụp xuống, đung đưa theo nhịp khua
            if (limp > 0f)
            {
                droop = limp * _roll;
                endRot = Quaternion.Normalize(endRot * Euler((l.Front ? 58f : 16f) * droop - 120f * paw.Z / l.Len * droop * (l.Front ? 1f : 0.5f), 0f, 0f));
            }
            bool rest = lie > 0.02f || sit > 0.02f || lifted > 0.05f || aim > 0f || MathF.Abs(_roll) > 0.02f, check = rest || swing > 0.02f || (loose > 0f && m > 0.01f);
            Vector3 pole = Rotate(pw, l.Front ? new Vector3(l.Side * 0.22f, 0.12f * lie, -1f) : new Vector3(l.Side * 0.16f, 0.35f * Math.Max(lie, sit), 1f));
            float room = (1f - aim) * (1f - _roll) * (1f - lifted), free = Math.Max(lifted, Math.Max(lie, sit)) * (1f - aim);
            float hung = lifted * (1f - aim) * (1f - _roll) * (1f - lie) * (1f - MathF.Abs(side)) * (1f - limp);
            if (free > 0f)   // chân vươn ngang / vươn lên: khuỷu xoay theo chân. Giữ nguyên "khuỷu ra sau" thì lúc chân đi ngang qua hướng đó khuỷu lật cái rụp
            {
                Vector3 leg = Roomy(l, joint, target, room) - joint, hang = Rotate(pw, l.Home - Rig.Rest[l.Upper]);
                if (leg.LengthSquared() > 1e-6f) pole = Vector3.Lerp(Vector3.Normalize(pole), Vector3.Normalize(Rotate(FromTo(hang, leg), pole)), free);
            }
            float give = 0f;
            if (loose > 0f && m > 0f)   // đang đi: gối mềm, thân đã hạ thấp chút (Flow) nên lúc chống giữa nhịp bàn chân vẫn chạm đất
            {
                float still = (Rig.Rest[l.End] - Rig.Rest[l.Upper]).Length() / Math.Max(1e-4f, Rig.Length(l.Upper, l.Mid) + Rig.Length(l.Mid, l.End));
                give = loose * m * Clamp(1f - still + 0.07f, 0.03f, 0.16f) * (1f - lie) * (1f - sit) * (1f - aim);
            }
            if (l.Foot >= 0)
            {
                Quaternion heel = endRot;
                float slope = MathF.Atan2(-l.EndToFoot.Y, Math.Max(1e-4f, l.EndToFoot.Z)) / Deg;
                if (flat > 0f)   // hạ gót: xương bàn chân từ chỗ dốc đứng nằm rạp xuống đất
                {
                    heel = Quaternion.Normalize(endRot * Euler(-(slope - 9f) * flat * (1f - lifted), 0f, 0f));
                }
                Vector3 ankle = Hung(l, joint, Roomy(l, joint, target - Rotate(heel, l.EndToFoot), room), pw, hung);
                Rig.Ik2(l.Upper, l.Mid, l.End, ankle, Splay(l, pole, ankle - joint, pw, free), heel, 1f, give);
                Rig.FkBone(l.Foot);
                if (flat > 0f) Rig.SetWorldRot(l.Foot, droop > 0f ? Quaternion.Normalize(endRot * Euler(26f * droop, 0f, 0f)) : endRot);
                if (check)
                    for (int pass = 0; pass < 3; pass++)   // da gót / bàn còn dưới đất: nâng cả bàn, rồi nhấc gót
                    {
                        float toe = Math.Max(0f, -LowestSkin(l.Foot)), sunk = Math.Max(0f, -LowestSkin(l.End) - toe);
                        if (sunk + toe < 0.001f) break;
                        target += Up * toe;
                        heel = Quaternion.Normalize(heel * Euler(MathF.Asin(Clamp(sunk / Math.Max(1e-4f, l.EndToFoot.Length()), 0f, 0.7f)) / Deg, 0f, 0f));
                        ankle = Hung(l, joint, Roomy(l, joint, target - Rotate(heel, l.EndToFoot), room), pw, hung);
                        Rig.Ik2(l.Upper, l.Mid, l.End, ankle, Splay(l, pole, ankle - joint, pw, free), heel, 1f, give);
                        Rig.FkBone(l.Foot);
                        Rig.SetWorldRot(l.Foot, endRot);
                    }
            }
            else
            {
                Rig.Ik2(l.Upper, l.Mid, l.End, Roomy(l, joint, target, room), pole, endRot, 1f, give);
                float sunk = check ? -LowestSkin(l.End) : 0f;
                if (loose > 0f) sunk = Math.Max(0f, sunk - 0.003f);   // nâng dần từ 0, không bật cái rụp ở mốc 3 mm
                if (sunk > (loose > 0f ? 0f : 0.003f)) Rig.Ik2(l.Upper, l.Mid, l.End, Roomy(l, joint, target += Up * sunk, room), pole, endRot, 1f, give);
            }
            Untwist(i, l);
            if (rest && !Contacts(ref p)) SwingKnee(l, 0.004f);
        }

        private readonly float[] _twist = new float[4];

        /// <summary>
        /// IK xoay từng đốt theo đường ngắn nhất nên bàn chân phải tự vặn hết cho đúng hướng (giơ tay cào: cổ chân vặn 70–170°) — da cổ chân xoắn bẹp như
        /// giấy gói kẹo, cẳng chân mỏng như dải ruy băng. Chia cú vặn đó đều cho cánh tay, cẳng tay, bàn: vặn quanh chính trục của đốt nên khớp đứng yên.
        /// Vặn ít (đi, đứng) thì không đụng tới.
        /// </summary>
        private void Untwist(int i, Leg l)
        {
            Vector3 low = Rig.Rest[l.End] - Rig.Rest[l.Mid];
            if (low.LengthSquared() < 1e-8f) return;
            low = Vector3.Normalize(low);
            Quaternion r = Quaternion.Normalize(Inv(Rig.WorldRot[l.Mid]) * Rig.WorldRot[l.End]);
            float t = BodyTrack.Wrap(2f * MathF.Atan2(Vector3.Dot(new Vector3(r.X, r.Y, r.Z), low), r.W) / Deg), run = t + 360f * MathF.Round((_twist[i] - t) / 360f);
            if (MathF.Abs(run) > 250f) run = t;   // quá nửa vòng vẫn đi tiếp 1 chiều cho liền mạch, hơn nữa thì quay về đường ngắn
            _twist[i] = run;
            float k = Smooth(12f, 45f, MathF.Abs(run));
            if (k <= 0f) return;
            Vector3 a = Rig.WorldPos[l.Mid] - Rig.WorldPos[l.Upper], b = Rig.WorldPos[l.End] - Rig.WorldPos[l.Mid];
            if (a.LengthSquared() < 1e-8f || b.LengthSquared() < 1e-8f) return;
            Quaternion mid = Rig.WorldRot[l.Mid], end = Rig.WorldRot[l.End], foot = l.Foot >= 0 ? Rig.WorldRot[l.Foot] : Quaternion.Identity;
            Rig.SetWorldRot(l.Upper, Quaternion.Normalize(Axis(a, run * k / 3f) * Rig.WorldRot[l.Upper]));
            Rig.FkBone(l.Mid);
            Rig.SetWorldRot(l.Mid, Quaternion.Normalize(Axis(b, run * k * 2f / 3f) * mid));
            PlaceFoot(l, end, foot);
        }

        /// <summary>
        /// Cổ chân `e` mà nằm sát ngay dưới khớp háng / vai thì gối gập tịt: nhích 1 mm là gối quét nửa vòng. Giữ 1 khoảng tối thiểu bằng cách dạt
        /// cổ chân ngang ra (chân sau ra ngoài, chân trước ra trước), độ cao không đổi.
        /// </summary>
        private Vector3 Roomy(Leg l, Vector3 joint, Vector3 e, float weight)
        {
            if (weight <= 0f) return e;
            float l1 = Rig.Length(l.Upper, l.Mid), l2 = Rig.Length(l.Mid, l.End), need = Math.Abs(l1 - l2) + 0.3f * Math.Min(l1, l2);
            Vector3 up = Up, d = e - joint;
            float high = Vector3.Dot(d, up), far = need * need - high * high;
            d -= up * high;
            float gap = far - d.LengthSquared();
            if (gap <= 0f) return e;
            Vector3 fwd = Yawed(Rig.ParentRot(l.Upper)), way = l.Front ? fwd : Vector3.Normalize(new Vector3(fwd.Z, 0f, -fwd.X) * l.Side + fwd * 0.35f);
            float a = Vector3.Dot(d, way);
            return e + way * ((MathF.Sqrt(a * a + gap) - a) * weight);
        }

        /// <summary>
        /// Chân đang bay mà rút lên sát háng (nhảy xuống, co chân): cổ chân đi ngang ngay dưới khớp thì gối lật nửa vòng trong 1 khung. Giữ cổ chân
        /// luôn cách khớp 1 khoảng về phía chân buông theo hông — hướng đó quay liền mạch cùng thân nên gối không có chỗ nào để lật.
        /// </summary>
        private Vector3 Hung(Leg l, Vector3 joint, Vector3 e, Quaternion pw, float weight)
        {
            if (weight <= 0f) return e;
            float l1 = Rig.Length(l.Upper, l.Mid), l2 = Rig.Length(l.Mid, l.End), need = Math.Abs(l1 - l2) + 0.45f * Math.Min(l1, l2);
            Vector3 way = Rotate(pw, Vector3.Normalize(l.Home - Rig.Rest[l.Upper])), d = e - joint;
            float a = Vector3.Dot(d, way), gap = need * need - (d.LengthSquared() - a * a);
            if (gap <= 0f) return e;
            float push = MathF.Sqrt(gap) - a;   // còn phải xuôi theo chân bao nhiêu nữa
            return push <= 0f ? e : e + way * (push * weight * Smooth(-1f, -0.2f, a / need));
        }

        /// <summary>
        /// Chân co sát hông mà hướng gập gối gần trùng với hướng hông → cổ chân thì nhích 1 chút là gối lật nửa vòng: lúc đó cho gối dạng ra ngoài.
        /// </summary>
        private static Vector3 Splay(Leg l, Vector3 pole, Vector3 d, Quaternion pw, float weight)
        {
            if (weight <= 0f || d.LengthSquared() < 1e-8f || pole.LengthSquared() < 1e-8f) return pole;
            pole = Vector3.Normalize(pole);
            float along = MathF.Abs(Vector3.Dot(pole, Vector3.Normalize(d)));
            return pole + Rotate(pw, Vector3.UnitX) * (l.Side * 1.2f * weight * Smooth(0.72f, 1f, along));
        }

        /// <summary>Bàn chân thò ra khỏi khớp bao xa (m): đẩy khỏi tường đủ cho cả ngón, vuốt.</summary>
        private float PawReach(Leg l)
        {
            if (l.Reach > 0f) return l.Reach;
            int b = l.Foot >= 0 ? l.Foot : l.End;
            float far = PawThick * 0.4f;
            if (Fit != null && Fit.Legs.TryGetValue(Rig.Names[b], out List<BodyFit.Point> pts))
                for (int i = 0; i < pts.Count; i++) far = Math.Max(far, 0.9f * (pts[i].At - Rig.Rest[b]).Length());
            return l.Reach = Math.Min(far, 1.4f * PawThick);
        }

        /// <summary>Da của 1 đốt chân thấp nhất cách đất bao nhiêu (m model, âm = lún), so với lúc đứng yên.</summary>
        private float LowestSkin(int bone)
        {
            if (Fit == null || bone < 0) return 0f;
            if (Fit.Skin != null && Fit.Skin.Has(Rig.Names[bone])) return SkinLow(bone, out _) - Fit.Skin.Still(Rig.Names[bone]);
            if (!Fit.Legs.TryGetValue(Rig.Names[bone], out List<BodyFit.Point> pts)) return 0f;
            float low = float.MaxValue, still = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                low = Math.Min(low, Height(Rig.WorldPos[bone] + Rotate(Rig.WorldRot[bone], pts[i].At - Rig.Rest[bone])));
                still = Math.Min(still, pts[i].At.Y);
            }
            return low - still;
        }

        /// <summary>Hướng trước của 1 khung xương chiếu xuống mặt phẳng ngang.</summary>
        private static Vector3 Yawed(Quaternion q)
        {
            Vector3 f = Rotate(q, Vector3.UnitZ);
            f.Y = 0f;
            float l = f.Length();
            return l > 1e-3f ? f / l : Vector3.UnitZ;
        }

        /// <summary>Bàn chân trước đang giơ: đẩy ra khỏi khối ngực và khối đầu (không cào xuyên cổ họng, không thọc vào mặt).</summary>
        private Vector3 KeepOut(Vector3 paw, Leg l, float k)
        {
            if (Fit == null || !l.Front || Chest < 0) return paw;
            Vector3 was = paw;
            float r = PawThick * 0.55f;
            // ngực: khối con nhộng nằm dọc thân, bán kính nửa bề ngang, đầu trước bo tròn (hướng đẩy đổi liền mạch, chân không bật từ bên hông ra trước ngực)
            Quaternion cw = Rig.WorldRot[Chest];
            Vector3 q = Rotate(Inv(cw), paw - Rig.WorldPos[Chest]);
            float w = Fit.HalfWidth * 0.8f + r, front = 0.34f * TorsoLen + r - w;
            var axis = new Vector3(0f, 0f, Clamp(q.Z, Math.Min(-TorsoLen, front), front));
            Vector3 off = q - axis;
            float len = off.Length();
            if (len < w && q.Z > -TorsoLen)
            {
                off = len > 1e-4f ? off / len : new Vector3(l.Side, 0f, 0f);
                paw = Rig.WorldPos[Chest] + Rotate(cw, axis + off * w);
            }
            if (Head >= 0 && Fit.HeadRadius > 0f)
            {
                int top = Neck >= 0 ? Neck : Head;   // đầu chưa giải: lấy vị trí theo cổ của khung này
                Vector3 c = Rig.WorldPos[top] + Rotate(Rig.WorldRot[top], Fit.HeadCenter - Rig.Rest[top]);
                Vector3 d = paw - c;
                len = d.Length();
                float need = Fit.HeadRadius * 0.82f + r;
                if (len < need && len > 1e-4f) paw = c + d * (need / len);
            }
            return Vector3.Lerp(was, paw, Clamp01(k * 1.5f));
        }

        protected override bool BodyBall(int k, out Vector3 center, out float radius)
        {
            center = Vector3.Zero;
            radius = 0f;
            if (k == 3)   // mõm: vật nhỏ (cột, chân ghế) lọt giữa các điểm da vẫn không đâm vào mặt
            {
                int mouth = Rig["socket_mouth"];
                if (mouth < 0 || Fit == null || Fit.HeadRadius <= 0f) return true;
                center = Rig.WorldPos[mouth] - Rotate(Rig.WorldRot[mouth], new Vector3(0f, 0f, 0.3f * Fit.HeadRadius));
                radius = Fit.HeadRadius * 0.5f;
                return true;
            }
            if (k > 3)   // da nhô ra: mõm, tai, mông lúc ngồi, bụng...
            {
                int i = k - 4;
                if (Fit == null || i >= Fit.Head.Count + Fit.Torso.Count + Fit.Rump.Count) return false;
                int j = i - Fit.Head.Count;
                BodyFit.Point p = j < 0 ? Fit.Head[i] : j < Fit.Torso.Count ? Fit.Torso[j] : Fit.Rump[j - Fit.Torso.Count];
                int on = Rig[p.Bone];
                if (on < 0) return true;
                center = Rig.WorldPos[on] + Rotate(Rig.WorldRot[on], p.At - Rig.Rest[on]);
                radius = 0.02f;   // chừa lớp lông
                return true;
            }
            int b = k == 0 ? Head : k == 1 ? Chest : Body;
            if (b < 0) return true;
            float half = Fit != null ? Fit.HalfWidth : 0.5f * Math.Abs(Legs[FL].Home.X - Legs[FR].Home.X) + 0.02f;
            if (k == 0)
            {
                Vector3 at = Fit != null && Fit.HeadRadius > 0f ? Fit.HeadCenter : Spec.HeadCenter;
                center = Rig.WorldPos[b] + Rotate(Rig.WorldRot[b], at - Rig.Rest[b]);
                radius = Fit != null && Fit.HeadRadius > 0f ? Fit.HeadRadius * 0.95f : half * 1.1f;
                return true;
            }
            center = Rig.WorldPos[b];
            radius = half;
            return true;
        }

        protected override SitBox SitExtent()
        {
            var body = new List<Vector3>();
            var head = new List<Vector3>();
            Quaternion back = Inv(Euler(0f, Track.Goal, 0f));
            void Put(List<Vector3> into, List<BodyFit.Point> pts)
            {
                foreach (BodyFit.Point p in pts)
                {
                    int b = Rig[p.Bone];
                    if (b >= 0) into.Add(Rotate(back, ToWorld(Rig.WorldPos[b] + Rotate(Rig.WorldRot[b], p.At - Rig.Rest[b])) - Track.Pos));
                }
            }
            Put(body, Fit.Torso);
            Put(body, Fit.Rump);
            foreach (KeyValuePair<string, List<BodyFit.Point>> leg in Fit.Legs) Put(body, leg.Value);
            Put(head, Fit.Head);
            return SeatFit.Of(body, head, 0.06f);
        }

        // ---------------------------------------------------------------- đuôi, tai chạy trễ

        protected override void Swing(float dt, ref MotionPose p)
        {
            if (Springs != null && Springs.Any)
            {
                // nằm: bụng, ngực, mông bẹp lên; thở: bụng phập phồng (ngủ thì sâu và chậm)
                float down = Math.Max(Clamp01(p.Lie), 0.4f * Clamp01(p.Sit)) * (1f - _air), flat = Press;
                float breath = MathF.Sin(Clock * (Sleep ? 1.8f : 2.6f + 2f * Run)) * (Sleep ? 0.010f : 0.005f);
                Vector3 up = Up;
                Springs.Press(SoftFlesh.Belly, up * (flat * down) - Vector3.UnitY * breath * (1f - 0.6f * down) + Vector3.UnitY * breath * down);
                Springs.Press(SoftFlesh.Bust, up * (0.7f * flat * Clamp01(p.Lie)));
                Springs.Press(SoftFlesh.Rump, up * (0.5f * flat * down));
            }
            Sag();
            Ears(dt);
            if (_chain == null) return;
            if (Track.Jumped) _chain.Reset();
            int from = Body >= 0 ? Body : 0, to = Chest >= 0 ? Chest : from;
            _chain.BodyA = World(Rig.WorldPos[from]);
            _chain.BodyB = World(Rig.WorldPos[to]);
            _chain.BodyRadius = Fit != null ? Fit.HalfWidth * 0.86f * Scale : 0f;
            float loose = Math.Max(Clamp01(p.Lie), 0.6f * _air);
            _chain.OnPlank = Plank.HasValue;
            if (Plank.HasValue)
            {
                Quaternion face = Euler(0f, Track.Goal, 0f);
                _chain.PlankAt = Track.Pos + Rotate(face, new Vector3(0f, 0f, Plank.Value.Z));
                _chain.PlankRight = Rotate(face, Vector3.UnitX);
                _chain.PlankHalf = Plank.Value.X;
                _chain.PlankDeep = Plank.Value.Y;
                loose = Math.Max(loose, 0.5f);
            }
            _chain.Step(dt, Scale, Track.Pos.Y + FloorY, Wind * 2.2f, loose, Bathing ? null : Solids, World, Model);
            Drape(dt, ref p);
        }

        /// <summary>Tai là 1 lò xo nhẹ gắn lên đầu: đầu quay / nhún thì tai ngả trễ rồi bật lại, gió thổi thì rung.</summary>
        private void Ears(float dt)
        {
            if (Head < 0 || (EarL < 0 && EarR < 0)) return;
            Vector3 at = World(EarL >= 0 ? Rig.WorldPos[EarL] : Rig.WorldPos[EarR]);
            if (!_headReady || Track.Jumped)
            {
                _headReady = true;
                _headWas = at;
                _headVel = Vector3.Zero;
            }
            Vector3 vel = (at - _headWas) / dt, acc = (vel - _headVel) / dt;
            _headWas = at;
            _headVel = vel;
            float al = acc.Length();
            if (al > 40f) acc *= 40f / al;
            Vector3 push = Rotate(Inv(Rig.WorldRot[Head]), Model(Wind * 3f - acc * 1.4f)) * Scale;   // khung đầu, m/s²
            const float w = 34f, z = 0.28f;
            float h = dt / 2f;
            for (int k = 0; k < 2; k++)
            {
                _earPitchV += (-w * w * _earPitch - 2f * z * w * _earPitchV + push.Z * 230f) * h;
                _earPitch += _earPitchV * h;
                _earYawV += (-w * w * _earYaw - 2f * z * w * _earYawV - push.X * 230f) * h;
                _earYaw += _earYawV * h;
            }
            _earPitch = Clamp(_earPitch, -14f, 14f);
            _earYaw = Clamp(_earYaw, -12f, 12f);
            if (!float.IsFinite(_earPitch + _earYaw + _earPitchV + _earYawV)) _earPitch = _earYaw = _earPitchV = _earYawV = 0f;
            Quaternion q = Euler(_earPitch, 0f, _earYaw);
            for (int e = 0; e < 2; e++)
            {
                int b = e == 0 ? EarL : EarR;
                if (b < 0) continue;
                Rig.Turn(b, q);
                Rig.FkFrom(b);
            }
        }

        // ---------------------------------------------------------------- nhảy

        /// <summary>
        /// Cú nhảy có đủ nhịp: rụt người lấy đà (mông hạ, đuôi quật xuống) → 2 chân sau đạp duỗi thẳng, mũi hướng lên → giữa chừng co 4 chân →
        /// chúi xuống, 2 chân trước vươn đón đất → chạm đất bằng chân trước, thân nhún lún rồi bật lại. Mỗi kiểu nhấn 1 đoạn khác nhau.
        /// </summary>
        protected override void JumpPose(JumpMove j, ref MotionPose p)
        {
            float level = p.BodyPitch;
            float up = j.Kind == JumpKind.Up ? 1f : 0f, down = j.Kind == JumpKind.Down ? 1f : 0f;
            float air = j.S, fly = j.Flying ? 1f : 0f;
            float ant = j.T < j.Ant ? Smooth(j.A) : 1f - Smooth(0f, 0.18f, air);
            float push = fly * Smooth(0f, 0.12f, air) * (1f - Smooth(0.18f, 0.5f, air));
            float tuck = fly * Smooth(0.15f, 0.42f, air) * (1f - Smooth(0.55f, 0.85f, air));
            float reach = j.T >= j.Ant + j.Air ? 1f - Smooth(0f, 0.35f, j.L) : fly * Smooth(0.52f, 0.85f, air);   // chạm đất rồi mới thả dần, thân không gập cái rụp
            float land = j.L > 0f && j.On ? Swell(j.L) : 0f;
            // chạm đất: chân đứng lại nhưng thân còn rơi tiếp theo đà, chân gập lại hãm dần (không khựng), rồi mới tới nhịp nhún
            float past = j.T - j.Ant - j.Air;
            if (past > 0f)
            {
                float fall = j.Fall / Math.Max(1e-3f, Scale), room = Math.Max(0.015f, 0.4f * (Fit != null ? Fit.BellyY : 0.5f * LegH));
                float hold = Math.Min(Absorb, room * MathF.E / Math.Max(0.1f, fall));   // chân ngắn mà rơi nhanh: hãm gấp hơn, bụng không đập đất
                float sink = past * MathF.Exp(-past / hold) * (1f - Smooth(0.55f, 1f, j.L));
                p.Drop -= fall * sink;
                p.Shift += new Vector3(j.Glide.X, 0f, j.Glide.Y) * (sink / Math.Max(1e-3f, Scale));
            }

            p.Crouch += (0.75f + 0.25f * up) * ant + 0.62f * land;
            p.BodyPitch += (-7f - 9f * up + 12f * down) * ant - (20f + 14f * up - 26f * down) * push + (13f + 10f * down) * reach + (8f + 6f * down) * land;
            p.HeadPitch += (-12f - 16f * up + 24f * down) * ant - 6f * push + 8f * reach + 5f * land;
            p.Shift += new Vector3(0f, 0f, -0.1f * ant) * BackLen;
            p.TailLift += -16f * ant + 18f * push - 10f * reach + 10f * land;
            p.EarBack += 0.5f * push + 0.35f * land;
            p.Squash += -0.05f * ant + 0.05f * push - 0.05f * land;

            // chân (chỉ có tác dụng khi rời đất): sau đạp thẳng ra sau, giữa co lại, trước vươn xuống đón đất
            Vector3 back = new Vector3(0f, 0.04f, -0.42f) * BackLen * push + new Vector3(0f, 0.36f, 0.16f) * BackLen * tuck + new Vector3(0f, 0.16f, -0.05f) * BackLen * reach;
            Vector3 front = new Vector3(0f, 0.42f, 0.12f) * FrontLen * push + new Vector3(0f, 0.4f, 0.02f) * FrontLen * tuck + new Vector3(0f, 0.06f, 0.3f) * FrontLen * reach;
            if (fly > 0f || reach > 0f)
            {
                p.PawFL += front;
                p.PawFR += front;
                p.PawBL += back;
                p.PawBR += back;
            }
            float mid = fly * Bell(air);
            switch (j.Kind)
            {
                case JumpKind.Pronk:   // bật thẳng bằng cả 4 chân, lưng cong vồng, chân buông cứng như lò xo
                    p.Arch += 0.8f * mid;
                    p.PawFL -= new Vector3(0f, 0.22f, 0f) * FrontLen * mid;
                    p.PawFR -= new Vector3(0f, 0.22f, 0f) * FrontLen * mid;
                    p.PawBL -= new Vector3(0f, 0.2f, 0f) * BackLen * mid;
                    p.PawBR -= new Vector3(0f, 0.2f, 0f) * BackLen * mid;
                    p.TailLift += 26f * mid;
                    p.HeadPitch += 10f * mid;
                    break;
                case JumpKind.Twist:   // xoáy người: ngực văng sang 1 bên, 2 chân sau đá hất sang bên kia
                    p.Bend += j.Side * 52f * MathF.Sin(air * Tau) * fly;
                    p.BodyRoll += j.Side * 24f * mid;
                    p.PawBL += new Vector3(-j.Side * 0.3f, 0.1f, -0.25f) * BackLen * mid;
                    p.PawBR += new Vector3(-j.Side * 0.3f, 0.1f, -0.25f) * BackLen * mid;
                    p.HeadYaw += -j.Side * 26f * mid;
                    p.Jaw += 12f * mid;
                    break;
                case JumpKind.Bounce:   // 2 nhịp nhún: chồm chân trước lên rồi đá mông lên
                {
                    float a = Bell(Clamp01(air * 2f)) * fly, b = Bell(Clamp01(air * 2f - 1f)) * fly;
                    p.BodyPitch += -15f * a + 21f * b;
                    p.TailLift += 22f * b;
                    p.TailWag += 0.8f * fly;
                    p.HeadPitch += -6f * a - 14f * b;
                    p.PawBL += new Vector3(0f, 0.05f, -0.4f) * BackLen * b;
                    p.PawBR += new Vector3(0f, 0.05f, -0.4f) * BackLen * b;
                    break;
                }
                case JumpKind.Up:   // phóng lên: 2 chân trước với lên mép trước, thân dài ra, 2 chân sau thu lên sau cùng
                {
                    float hook = fly * Smooth(0.1f, 0.45f, air) * (1f - Smooth(0.7f, 1f, air));
                    p.PawFL += new Vector3(0f, 0.28f, 0.42f) * FrontLen * hook;
                    p.PawFR += new Vector3(0f, 0.28f, 0.42f) * FrontLen * hook;
                    p.PawBL += new Vector3(0f, 0f, -0.18f) * BackLen * hook;
                    p.PawBR += new Vector3(0f, 0f, -0.18f) * BackLen * hook;
                    p.Arch -= 0.45f * hook;
                    p.NeckReach += 0.4f * hook;
                    break;
                }
                case JumpKind.Down:   // nhảy xuống: thò đầu nhìn, 2 chân trước duỗi thẳng xuống đón đất, mông lên cao
                    p.PawFL += new Vector3(0f, -0.3f, 0.12f) * FrontLen * tuck;
                    p.PawFR += new Vector3(0f, -0.3f, 0.12f) * FrontLen * tuck;
                    p.NeckReach += 0.35f * ant;
                    p.TailLift += 20f * tuck;
                    Vector3 up2 = new Vector3(0f, 0.34f, -0.08f) * (BackLen * fly * Smooth(0.35f, 0.6f, air) * (1f - Smooth(0.88f, 1f, air)));   // chân sau thu cao qua khỏi mép
                    p.PawBL += up2;
                    p.PawBR += up2;
                    break;
            }
            // chúi người quanh VAI chứ không quanh hông: mông vểnh lên, ngực không cắm xuống đất (vai mà sụp thì khuỷu gập tịt)
            float dive = p.BodyPitch - level;
            if (dive > 0f) p.Drop += 0.65f * TorsoLen * MathF.Sin(Math.Min(dive, 60f) * Deg);
        }

        /// <summary>Thời gian chân hãm cú rơi (giây).</summary>
        private const float Absorb = 0.05f;

        /// <summary>Nhịp nhún sau khi đáp: êm lúc vào, sâu nhất ở 1/3, êm lúc ra.</summary>
        private static float Swell(float t)
        {
            float s = MathF.Sin(Pi * MathF.Pow(t, 0.72f));
            return s * s;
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
                float loose = Math.Max(MathF.Abs(Clamp(p.Side, -1f, 1f)), Clamp01(p.Belly));   // nằm nghiêng, nằm ngửa: đầu buông theo ngực, không cố giữ thẳng đứng
                Quaternion want = Slerp(cw, Quaternion.Identity, Lerp(Stab, 0.2f, loose)) * Euler(p.HeadPitch + HeadBase + own * 0.3f, p.HeadYaw + own, p.HeadRoll)
                                  * Inv(FaceRest);   // model gen sẵn đầu ngoái: bù để mặt nhìn đúng hướng muốn
                Quaternion rel = Inv(cw) * want;
                if (RigidMesh && p.Lie > 0f) rel = Within(rel, Lerp(180f, NeckTurnMost, Smooth(0f, 0.8f, p.Lie)));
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
                    if (RigidMesh)   // model 3D: đầu nặng gắn thẳng vào ngực qua 1 đốt cổ, để cổ gánh bớt cho da khỏi gãy
                    {
                        Rig.Local[neck] = Quaternion.Normalize(n1 * Slerp(Quaternion.Identity, rest, ModelPose.NeckShare));
                        rest = Slerp(Quaternion.Identity, rest, 1f - ModelPose.NeckShare);
                    }
                    Rig.Local[head] = rest;
                }
                else Rig.Local[head] = rel;
            }
            Rig.Fk();
        }

        /// <summary>Góc quay không quá `most` độ (chặn mềm: tới gần mới bắt đầu hãm).</summary>
        private static Quaternion Within(Quaternion q, float most)
        {
            float deg = 2f * MathF.Acos(Math.Min(1f, MathF.Abs(q.W))) / Deg;
            if (deg < 1e-3f || most >= 180f) return q;
            float soft = 0.6f * most, to = deg <= soft ? deg : soft + (most - soft) * MathF.Tanh((deg - soft) / (most - soft));
            return Slerp(Quaternion.Identity, q, to / deg);
        }

        private Vector3 _headCalm;
        private float _headHold;

        /// <summary>
        /// Lúc đi, mèo giữ đầu gần như trôi thẳng: thân nhấp nhô bên dưới, cổ co duỗi bù lại (25/12). Đầu gắn cứng vào ngực thì mỗi bước cả mặt nảy
        /// lên xuống gần 2 cm, nhìn cận là thấy run. Chạy nảy thì bù ít hơn (đầu có nhún theo mới ra sức chạy); đang làm việc khác thì thôi.
        /// </summary>
        private void SteadyHead(float dt, float m, ref MotionPose p)
        {
            if (Neck < 0 || Head < 0) return;
            float lift = (RootPos.Y - FloorY) / Math.Max(1e-4f, Scale);
            Vector3 at = Rig.WorldPos[Head] + new Vector3(0f, lift, 0f);
            bool calm = m > 0.05f && !Busy && !Track.Jumped && !Jump.On && MathF.Abs(p.Spin) < 4f && MathF.Abs(p.RollSide) < 4f && p.Lie < 0.05f;
            if (_headHold <= 0f && !calm) return;
            if (_headHold <= 0f || Track.Jumped) _headCalm = at;
            _headHold = Damp(_headHold, calm ? m * (1f - 0.45f * Run) : 0f, calm ? 6f : 12f, dt);
            if (!calm && _headHold < 0.01f)
            {
                _headHold = 0f;
                return;
            }
            _headCalm = Vector3.Lerp(_headCalm, at, 1f - MathF.Exp(-4.5f * dt));   // chỗ đầu "muốn" ở: theo dáng chậm, bỏ nhịp bước
            Vector3 fix = _headCalm - at;
            float l = fix.Length(), most = 0.09f * LegH + 0.06f * NeckLen;
            if (l > 1e-6f) fix *= most * MathF.Tanh(l / most) / l;   // chặn mềm: cổ chỉ bù được chừng đó
            Rig.Offset[Neck] += Rotate(Inv(Rig.ParentRot(Neck)), fix * (0.85f * _headHold));
            Rig.FkFrom(Neck);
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
            float lift0 = TailBaseLift + p.TailLift - Droop * 18f - SleepBlend * 8f - 26f * Clamp01(p.Lie) * (HasTailWeight ? 1f : 0f);
            float gaitWave = Gait * Tau;
            for (int i = 0; i < n; i++)
            {
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float wave = MathF.Sin(Clock * rate - i * 0.7f) * amp * (0.45f + k * 0.8f) + MathF.Sin(gaitWave - i * 0.6f) * 5f * m;
                float swing = (p.TailSwing + p.Bend * TailBendSign * 1.3f) * (i == 0 ? 0.55f : 0.2f);
                float curl = p.TailCurl * TailCurlDeg * (0.35f + k) * (p.Curl < 0f ? -1f : 1f);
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
