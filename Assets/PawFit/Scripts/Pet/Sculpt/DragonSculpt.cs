using System;
using System.Numerics;
using static PawFit.Pet.SculptCtx;

namespace PawFit.Pet
{
    /// <summary>
    /// Thân da liền loài Rồng (Phase 20): thân bò sát 4 chân, cổ dài 2 đốt, đầu mõm dài có lỗ mũi + gờ mày, 2 sừng cong, gai lưng, 2 cánh màng
    /// (vai → cẳng cánh → 3 ngón căng màng, khép sau lưng khi đứng), đuôi dài 6 đốt có chóp theo hệ, bụng vảy khoanh.
    /// 5 dạng hệ: Lửa (màng cánh + chóp đuôi lửa, bờm lửa), Nước (rồng phương Đông: râu dài, bờm vây, vây đuôi), Ánh Sáng (vảy vàng, vầng sừng sáng),
    /// Thép (vảy thép xếp lớp, sừng + vuốt thép), Bóng Tối (màng cánh đêm lấm tấm sao, mắt + gai phát sáng tím). Dòng Song Long: 2 cổ + 2 đầu.
    /// </summary>
    public static class DragonSculpt
    {
        private const int RBody = 0, RBelly = 1, RHead = 2, RSnout = 3, RHorn = 4, RMembrane = 5, RWingArm = 6, RLeg = 7, RClaw = 8, RTail = 9, RSpike = 10,
                          RFlame = 11, RFin = 12, RPlate = 13, RGlow = 14, RNostril = 15;

        public static SculptSpec Build(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            var c = new SculptCtx(dna, stage, form, shape);
            SculptSpec s = c.Spec;
            s.Cell = 0.0158f;   // rồng to: ô lưới to hơn để số đỉnh ngang các loài khác
            float young = c.Young;
            Vector3 main = c.Main, second = c.Second, accent = c.Accent, glow = c.Glow;
            bool eastern = c.Has(VariantFeature.Whiskers) || c.Is(AdultForm.Water);
            int heads = c.Has(VariantFeature.TwinHeads) ? 2 : 1;

            // ---------------------------------------------------------------- tỉ lệ
            float legF = 0.17f * c.LegL;
            float bodyLen = 0.5f * (1f + c.Shape.Slim * 0.08f) * (1f - 0.12f * young);
            float bw = 0.13f * c.BodyW, bh = 0.13f * (0.6f + c.BodyW * 0.4f);
            float yb = legF + bh * 0.65f;
            float headR = 0.13f * c.HeadK;
            float legR = 0.058f * c.LegT;
            Vector3 hip = V(0f, yb, -bodyLen * 0.32f), mid = V(0f, yb + 0.004f, 0f), chest = V(0f, yb + 0.02f, bodyLen * 0.3f);

            // ---------------------------------------------------------------- màu
            Surf Scales(Vector3 p, Vector3 n)
            {
                Vector3 col = main;
                float g = 0f;
                // vảy: lấm tấm sáng tối + gờ vảy theo nhiễu
                float sc = Noise.Value(p * 70f);
                col *= 0.86f + 0.24f * sc;
                if (c.Is(AdultForm.Fire)) { float ember = Smooth(0.72f, 0.78f, c.N(p, 18f, 1)); col = Vector3.Lerp(col, C("#FF9A3C"), ember); g = ember * 0.8f * c.FormK; }
                if (c.Is(AdultForm.Shadow)) { float star = Smooth(0.82f, 0.85f, c.N(p, 38f, 1)); col = Vector3.Lerp(col, glow, star); g = star * c.FormK; }
                if (c.Is(AdultForm.Light)) { float glint = Smooth(0.76f, 0.8f, c.N(p, 30f, 1)); col = Vector3.Lerp(col, Vector3.One, glint * 0.5f); g = glint * 0.5f * c.FormK; }
                Surf f = Skin(col, 0.4f);
                f.Glow = g;
                if (c.Is(AdultForm.Steel)) { f.Metal = 0.55f * c.FormK; f.Gloss = 0.62f; }
                if (c.Is(AdultForm.Light)) { f.Metal = 0.3f * c.FormK; f.Gloss = 0.66f; }
                return f;
            }
            s.Regions.Add((p, n) => // thân: bụng vảy khoanh sáng
            {
                Surf f = Scales(p, n);
                float belly = Smooth(-0.15f, -0.6f, n.Y) + Smooth(0.4f, 0.85f, n.Z) * Smooth(yb + bh * 0.3f, yb - bh * 0.3f, p.Y) * Smooth(chest.Z - 0.05f, chest.Z + 0.06f, p.Z);
                belly = Math.Min(1f, belly);
                Vector3 plate = Vector3.Lerp(second, second * 0.82f, Smooth(0.6f, 0.9f, (float)Math.Abs(Math.Sin(p.Z * 70f))));
                f.Color = Vector3.Lerp(f.Color, plate, belly);
                f.Glow *= 1f - belly;
                return f;
            });
            s.Regions.Add((p, n) => Skin(second, 0.35f));
            s.Regions.Add((p, n) => Scales(p, n));   // đầu
            s.Regions.Add((p, n) => { Surf f = Scales(p, n); f.Color = Vector3.Lerp(f.Color, second, Smooth(0f, -0.5f, n.Y)); return f; });   // mõm
            s.Regions.Add((p, n) => c.Is(AdultForm.Steel) ? Metal(C("#C9D1D9")) : c.Is(AdultForm.Light) ? Lit(Vector3.Lerp(C("#FFF3C2"), glow, 0.4f), 0.4f * c.FormK)
                                   : Horn(Vector3.Lerp(C("#F3E2C7"), accent, 0.25f)));   // sừng
            s.Regions.Add((p, n) => // màng cánh: sáng hơn, vân gân
            {
                Vector3 col = Vector3.Lerp(main, second, 0.5f);
                float vein = Smooth(0.85f, 0.95f, (float)Math.Abs(Math.Sin((p.X * 3f + p.Z * 2f) * 25f)));
                col = Vector3.Lerp(col, main * 0.7f, vein * 0.5f);
                float g = 0f;
                if (c.Is(AdultForm.Fire)) { col = Vector3.Lerp(col, C("#FF7A2A"), 0.55f); g = 0.45f * c.FormK; }
                if (c.Is(AdultForm.Shadow)) { float star = Smooth(0.8f, 0.83f, c.N(p, 40f, 1)); col = Vector3.Lerp(C("#2A2336"), glow, star); g = star * c.FormK; }
                return new Surf(col, 0.25f, 0.1f, 0f, g);
            });
            s.Regions.Add((p, n) => Scales(p, n));   // cẳng cánh
            s.Regions.Add((p, n) => Scales(p, n));   // chân
            s.Regions.Add((p, n) => c.Is(AdultForm.Steel) ? Metal(C("#DCE3EA")) : Horn(C("#F2E8DA")));   // vuốt
            s.Regions.Add((p, n) => Scales(p, n));   // đuôi
            s.Regions.Add((p, n) => c.Is(AdultForm.Shadow) ? Lit(glow, 0.8f * c.FormK) : c.Is(AdultForm.Steel) ? Metal(C("#AEB8C2")) : Horn(Vector3.Lerp(accent, C("#F3E2C7"), 0.3f)));   // gai lưng
            s.Regions.Add((p, n) => { float k = Smooth(0f, 1f, Noise.Value(p * 30f)); return Lit(Vector3.Lerp(C("#FFE9A0"), C("#FF5A1F"), k), 1f); });
            s.Regions.Add((p, n) => new Surf(Vector3.Lerp(C(c.Form?.Glow ?? "#7FDBFF"), Vector3.One, 0.2f), 0.6f, 0.1f, 0f, 0.3f * c.FormK));   // vây
            s.Regions.Add((p, n) => Metal(Vector3.Lerp(C("#6E7A86"), C("#D7DDE3"), Smooth(-0.2f, 0.8f, n.Y))));   // giáp thép
            s.Regions.Add((p, n) => Lit(glow, 1f));
            s.Regions.Add((p, n) => Skin(C("#2E2428"), 0.3f));   // lỗ mũi

            // ---------------------------------------------------------------- xương + thân
            c.Bone(SpeciesBones.Root, null, Vector3.Zero);
            c.Bone(SpeciesBones.Body, SpeciesBones.Root, hip);
            c.Bone("waist", SpeciesBones.Body, mid);
            c.Bone(SpeciesBones.Chest, "waist", chest);
            c.Bone(SpeciesBones.SocketBack, "waist", mid + V(0f, bh * 1.02f, 0f));
            c.Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, chest + V(0f, -bh * 0.05f, bh * 1.0f));
            c.Bone(SpeciesBones.SocketBelly, "waist", mid - V(0f, bh * 0.95f, 0f));
            s.Ellipsoid(SpeciesBones.Body, RBody, hip, V(bw * 0.95f, bh * 0.95f, bodyLen * 0.34f), 0.05f).Name = "body_rear";
            s.Ellipsoid("waist", RBody, mid, V(bw * 0.95f, bh * 0.95f, bodyLen * 0.32f), 0.07f);
            s.Ellipsoid(SpeciesBones.Chest, RBody, chest, V(bw * 1.06f * (1f + 0.12f * c.Fierce), bh * 1.08f, bodyLen * 0.3f), 0.07f).Name = "chest";
            s.Ellipsoid(SpeciesBones.Chest, RBelly, chest + V(0f, -bh * 0.3f, bh * 0.45f), V(bw * 0.72f, bh * 0.7f, bh * 0.55f), 0.05f);

            // ---------------------------------------------------------------- cổ + đầu (1 hoặc 2)
            for (int h = 1; h <= heads; h++)
            {
                float hx = heads == 2 ? (h == 1 ? -1f : 1f) * bw * 0.55f : 0f;
                string neckB = SpeciesBones.NeckN(h), headB = SpeciesBones.HeadN(h), jawB = SpeciesBones.JawN(h);
                Vector3 n0 = chest + V(hx * 0.6f, bh * 0.55f, bodyLen * 0.12f);
                Vector3 n1 = n0 + V(hx * 0.4f, bh * 0.85f, bodyLen * 0.14f);
                Vector3 headC = n1 + V(hx * 0.2f, headR * 0.75f, headR * 0.35f);
                c.Bone(neckB, SpeciesBones.Chest, n0);
                c.Bone(neckB + "_mid", neckB, n1);
                c.Bone(headB, neckB + "_mid", headC - V(0f, headR * 0.3f, headR * 0.3f));
                c.Bone(jawB, headB, headC + V(0f, -headR * 0.38f, headR * 0.15f));
                if (h == 1)
                {
                    c.Bone(SpeciesBones.SocketMouth, jawB, headC + V(0f, -headR * 0.3f, headR * 1.45f));
                    c.Bone(SpeciesBones.SocketHeadTop, headB, headC + V(0f, headR * 1.05f, 0f));
                    s.HeadTopY = headC.Y + headR * 1.6f;
                    s.HeadCenter = headC;
                    s.HeadRadius = headR;
                }
                Blob neckSeg = s.Cone(neckB, RBody, n0, n1, bh * 0.62f, bh * 0.5f, 0.06f);
                if (h == 1) neckSeg.Name = "neck_seg";
                s.Cone(neckB + "_mid", RBody, n1, headC + V(0f, -headR * 0.45f, -headR * 0.3f), bh * 0.5f, headR * 0.5f, 0.06f);
                Blob skull = s.Ellipsoid(headB, RHead, headC, V(headR * 0.95f, headR * 0.85f, headR * 0.9f), 0.04f);
                if (h == 1) skull.Name = "head_skull";
                Vector3 snout = headC + V(0f, -headR * 0.18f, headR * 0.85f);
                s.Ellipsoid(headB, RSnout, snout, V(headR * 0.55f, headR * 0.42f, headR * 0.6f), 0.06f);
                s.Ellipsoid(jawB, RSnout, headC + V(0f, -headR * 0.48f, headR * 0.72f), V(headR * 0.5f, headR * 0.2f, headR * 0.55f), 0.04f);
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    s.Ellipsoid(headB, RNostril, snout + V(sd * headR * 0.2f, headR * 0.22f, headR * 0.5f), V(headR * 0.06f, headR * 0.05f, headR * 0.05f), 0.01f, subtract: true);
                    s.Ellipsoid(headB, RHead, headC + V(sd * headR * 0.42f, headR * 0.38f, headR * 0.42f), V(headR * 0.25f, headR * 0.12f, headR * 0.2f), 0.03f);   // gờ mày
                    // sừng cong ra sau (2 đoạn)
                    string hb = (sd < 0 ? "horn_l" : "horn_r") + (h == 1 ? "" : "_" + h);
                    Vector3 h0 = headC + V(sd * headR * 0.5f, headR * 0.6f, -headR * 0.25f);
                    float hl = headR * (0.55f + 0.35f * (1f - young)) * (c.Is(AdultForm.Steel) ? 1.2f : 1f);
                    Vector3 h1 = h0 + V(sd * hl * 0.25f, hl * 0.6f, -hl * 0.45f), h2 = h1 + V(sd * hl * 0.05f, hl * 0.12f, -hl * 0.55f);
                    c.Bone(hb, headB, h0);
                    s.Cone(hb, RHorn, h0, h1, headR * 0.14f, headR * 0.08f, 0.02f);
                    s.Cone(hb, RHorn, h1, h2, headR * 0.08f, headR * 0.02f, 0.01f);
                    if (eastern && c.FormK > 0.5f)   // râu dài phương Đông
                    {
                        Vector3 w0 = snout + V(sd * headR * 0.45f, -headR * 0.05f, headR * 0.35f);
                        s.Cone(headB, RFin, w0, w0 + V(sd * headR * 0.9f, -headR * 0.35f, -headR * 0.2f), headR * 0.035f, headR * 0.01f, 0.008f);
                    }
                }
                if (eastern)   // bờm vây dọc cổ
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 m0 = Vector3.Lerp(n0, headC, 0.25f + k * 0.25f) + V(0f, bh * 0.4f, -bh * 0.25f);
                        s.Flat(k < 2 ? neckB : neckB + "_mid", RFin, m0, m0 + V(0f, bh * 0.45f * c.FormK, -bh * 0.35f), bh * 0.2f, bh * 0.04f, 0.015f, Vector3.UnitX, 0.25f);
                    }
                if (c.Is(AdultForm.Fire))   // bờm lửa sau đầu
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 f0 = headC + V(k * headR * 0.3f, headR * 0.55f, -headR * 0.55f);
                        s.Cone(headB, RFlame, f0, f0 + V(k * headR * 0.2f, headR * 0.45f, -headR * 0.45f) * c.FormK, headR * 0.15f, headR * 0.03f, 0.02f);
                    }
                float eyeR = headR * 0.27f * (1f + 0.12f * young);
                float eyeGlow = c.Is(AdultForm.Shadow) || c.Is(AdultForm.Light) ? 0.85f * c.FormK : 0f;
                c.Eye(headB, headC, V(-0.55f, 0.12f, 0.82f), eyeR, 0.6f, -1, young > 0.5f ? 0.17f : 0.1f, young > 0.5f ? 0.24f : 0.36f, eyeGlow);
                c.Eye(headB, headC, V(0.55f, 0.12f, 0.82f), eyeR, 0.6f, 1, young > 0.5f ? 0.17f : 0.1f, young > 0.5f ? 0.24f : 0.36f, eyeGlow);
            }

            // ---------------------------------------------------------------- 4 chân + 3 vuốt
            foreach (int side in new[] { -1, 1 })
            {
                for (int fb = 0; fb < 2; fb++)
                {
                    bool front = fb == 0;
                    string leg = front ? (side < 0 ? SpeciesBones.LegFL : SpeciesBones.LegFR) : (side < 0 ? SpeciesBones.LegBL : SpeciesBones.LegBR);
                    Vector3 top = front ? chest + V(side * bw * 0.6f, -bh * 0.2f, 0f) : hip + V(side * bw * 0.64f, -bh * 0.1f, 0f);
                    Vector3 knee = V(side * bw * 0.66f, legF * 0.55f, top.Z + (front ? 0.02f : 0.05f));
                    Vector3 foot = V(side * bw * 0.66f, legR * 0.8f, top.Z + (front ? 0.04f : -0.01f));
                    c.Bone(leg, front ? SpeciesBones.Chest : SpeciesBones.Body, top);
                    c.Bone(SpeciesBones.Lower(leg), leg, knee);
                    c.Bone(SpeciesBones.Foot(leg), SpeciesBones.Lower(leg), foot);
                    if (!front) s.Ellipsoid(leg, RLeg, top + V(side * bw * 0.05f, -bh * 0.25f, 0f), V(bw * 0.42f, bh * 0.8f, bodyLen * 0.18f), 0.06f);
                    s.Cone(leg, RLeg, top, knee, legR * 1.25f, legR, 0.05f);
                    s.Cone(SpeciesBones.Lower(leg), RLeg, knee, foot, legR, legR * 0.85f, 0.04f).Name = leg + "_shin";
                    s.Ellipsoid(SpeciesBones.Foot(leg), RLeg, foot + V(0f, -legR * 0.35f, legR * 0.4f), V(legR * 1.05f, legR * 0.6f, legR * 1.2f), 0.03f);
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 a = foot + V(k * legR * 0.5f, -legR * 0.45f, legR * 1.35f);
                        s.Cone(SpeciesBones.Foot(leg), RClaw, a, a + V(k * legR * 0.12f, -legR * 0.25f, legR * (c.Is(AdultForm.Steel) ? 0.65f : 0.45f)), legR * 0.17f, legR * 0.04f, 0.008f);
                    }
                }
            }

            // ---------------------------------------------------------------- cánh màng (khép sau lưng)
            float wingK = (0.75f + 0.35f * (1f - young)) * (c.Dna.Wing == 2 ? 1.15f : 1f);
            foreach (int side in new[] { -1, 1 })
            {
                string w = side < 0 ? SpeciesBones.WingL : SpeciesBones.WingR;
                Vector3 sh = chest + V(side * bw * 0.55f, bh * 0.75f, -bodyLen * 0.05f);
                Vector3 wrist = sh + V(side * bw * 0.9f, bh * 1.3f, -bodyLen * 0.2f) * wingK;
                c.Bone(w, SpeciesBones.Chest, sh);
                c.Bone(w + "_fore", w, wrist);
                s.Cone(w, RWingArm, sh, wrist, legR * 0.75f, legR * 0.45f, 0.03f);
                Vector3 last = wrist;
                for (int k = 0; k < 3; k++)   // 3 ngón căng màng tỏa xuống sau
                {
                    Vector3 tip = wrist + V(side * bw * (0.55f - k * 0.18f), -bh * (0.55f + k * 0.55f), -bodyLen * (0.25f + k * 0.12f)) * wingK;
                    s.Cone(w + "_fore", RWingArm, wrist, tip, legR * 0.32f, legR * 0.12f, 0.012f);
                    s.Flat(w + "_fore", RMembrane, Vector3.Lerp(wrist, tip, 0.1f), Vector3.Lerp(tip, last, 0.4f), bh * 0.42f * wingK, bh * 0.2f * wingK, 0.02f, V(side, 0.4f, 0f), 0.12f);
                    if (k == 0) c.Bone(SpeciesBones.Tip(w), w + "_fore", tip);
                    last = tip;
                }
                s.Flat(w, RMembrane, Vector3.Lerp(sh, wrist, 0.3f), Vector3.Lerp(last, sh, 0.3f), bh * 0.42f * wingK, bh * 0.3f * wingK, 0.03f, V(side, 0.4f, 0f), 0.12f);
            }

            // ---------------------------------------------------------------- đuôi dài + chóp theo hệ + gai lưng
            const int nt = 6;
            var tb = new string[nt];
            var tp = new Vector3[nt + 1];
            var tr = new float[nt + 1];
            float tailLen = 0.62f * c.TailL;
            Vector3 t0 = hip + V(0f, bh * 0.3f, -bodyLen * 0.28f);
            for (int i = 0; i <= nt; i++)
            {
                float u = i / (float)nt;
                tp[i] = t0 + V((float)Math.Sin(u * Math.PI) * 0.06f, -0.6f * bh * (float)Math.Sin(u * Math.PI * 0.8f) + 0.18f * u * u * u, -u) * V(1f, 1f, tailLen);
                tr[i] = bh * Lerp(0.72f, 0.14f, u);
                if (i < nt) tb[i] = SpeciesBones.TailN(i);
            }
            for (int i = 0; i < nt; i++) c.Bone(tb[i], i == 0 ? SpeciesBones.Body : tb[i - 1], tp[i]);
            c.Bone(SpeciesBones.SocketTailTip, tb[nt - 1], tp[nt]);
            c.Chain(tb, tp, tr, RTail, 0.04f);
            Vector3 dirT = Vector3.Normalize(tp[nt] - tp[nt - 1]);
            int tipRegion = c.Is(AdultForm.Fire) ? RFlame : eastern ? RFin : c.Is(AdultForm.Light) || c.Is(AdultForm.Shadow) ? RGlow : c.Is(AdultForm.Steel) ? RPlate : RSpike;
            s.Flat(tb[nt - 1], tipRegion, tp[nt] - dirT * tr[nt], tp[nt] + dirT * bh * 0.7f, bh * 0.38f, bh * 0.05f, 0.02f, eastern ? Vector3.UnitX : Vector3.UnitY, 0.2f);   // chóp đuôi hình mũi giáo / vây
            float spikeK = c.Is(AdultForm.Steel) ? 1.3f : 1f;
            Vector3[] backPts = { chest + V(0f, bh * 0.98f, 0f), mid + V(0f, bh * 0.95f, bodyLen * 0.12f), mid + V(0f, bh * 0.95f, -bodyLen * 0.12f), hip + V(0f, bh * 0.9f, 0f),
                                  tp[1] + V(0f, tr[1] * 0.85f, 0f), tp[2] + V(0f, tr[2] * 0.85f, 0f), tp[3] + V(0f, tr[3] * 0.85f, 0f) };
            string[] backBones = { SpeciesBones.Chest, "waist", "waist", SpeciesBones.Body, tb[1], tb[2], tb[3] };
            for (int k = 0; k < backPts.Length; k++)
            {
                if (eastern) break;   // rồng phương Đông: bờm vây thay cho gai
                float hs = bh * (0.32f - k * 0.025f) * spikeK * (0.6f + 0.4f * (1f - young));
                s.Flat(backBones[k], RSpike, backPts[k] - V(0f, hs * 0.3f, 0f), backPts[k] + V(0f, hs, -hs * 0.45f), hs * 0.42f, hs * 0.06f, 0.012f, Vector3.UnitX, 0.35f);
            }
            if (eastern)
                for (int k = 0; k < backPts.Length; k++)
                    s.Flat(backBones[k], RFin, backPts[k], backPts[k] + V(0f, bh * 0.35f * c.FormK, -bh * 0.3f), bh * 0.25f, bh * 0.04f, 0.015f, Vector3.UnitX, 0.22f);
            if (c.Is(AdultForm.Steel))   // vảy thép xếp lớp trên vai + lưng
                for (int k = 0; k < 3; k++)
                    s.Ellipsoid(k == 0 ? SpeciesBones.Chest : "waist", RPlate, Vector3.Lerp(chest, hip, k * 0.35f) + V(0f, bh * 0.82f, 0f), V(bw * 0.62f, bh * 0.22f, bodyLen * 0.14f) * c.FormK, 0.01f);
            return s;
        }
    }
}
