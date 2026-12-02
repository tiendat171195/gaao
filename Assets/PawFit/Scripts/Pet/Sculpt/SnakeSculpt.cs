using System;
using System.Collections.Generic;
using System.Numerics;
using static PawFit.Pet.SculptCtx;

namespace PawFit.Pet
{
    /// <summary>
    /// Thân da liền loài Rắn (Phase 20): thân uốn chữ S nằm trên đất (9 đốt sống spine_1..spine_9, từ thân ra chóp đuôi), cổ ngẩng cao như
    /// hổ mang (neck → head), đầu tròn to, mắt to, miệng cười, bụng có vảy khoanh sáng. Trườn = sóng chạy dọc các đốt; quấn / siết = cuộn đốt.
    /// 5 dạng hệ: Lửa (vảy đen nứt nham thạch phát sáng + mang bành), Nước (xanh ngọc + vây lưng mỏng), Ánh Sáng (vảy vàng + mào vầng),
    /// Thép (vảy đá xám ánh thép xếp lớp trên lưng + mắt xanh lạnh), Bóng Tối (tím thẫm + đốm độc xanh lục phát sáng).
    /// Dòng Mãng Xà Hai Đầu: 2 cổ + 2 đầu (head / head_2).
    /// </summary>
    public static class SnakeSculpt
    {
        private const int RBody = 0, RBelly = 1, RHead = 2, RMouth = 3, RHood = 4, RFin = 5, RPlate = 6, RGlow = 7, RTongue = 8;

        public static SculptSpec Build(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            var c = new SculptCtx(dna, stage, form, shape);
            SculptSpec s = c.Spec;
            s.Cell = 0.012f;
            float young = c.Young;
            Vector3 main = c.Main, second = c.Second, accent = c.Accent, glow = c.Glow;
            int coat = c.Variant?.Index ?? 0;   // 0 lục, 1 cạp nia (khoang đen trắng), 2 hổ mang, 3 sọc dưa, 4 san hô (khoang đỏ vàng đen), 5 hai đầu
            int heads = c.Has(VariantFeature.TwinHeads) ? 2 : 1;
            bool hood = c.Has(VariantFeature.CobraHood) || c.Is(AdultForm.Fire);

            float bodyR = 0.062f * c.BodyW * (1f + 0.1f * c.Shape.Bulk);
            float len = 0.95f * c.TailL * (1f - 0.18f * young);
            float headR = 0.085f * c.HeadK * (1f + 0.15f * young);
            float neckH = (0.24f + 0.05f * c.Fierce) * (1f - 0.2f * young);

            // ---------------------------------------------------------------- đường sống lưng: từ cổ (trước) ra chóp đuôi, uốn chữ S trên đất
            const int n = 10;
            var pts = new Vector3[n + 1];
            var rad = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                float x = (float)Math.Sin(u * Math.PI * 1.7f) * 0.22f * (0.35f + u);
                float z = 0.05f - u * len * 0.5f;
                float r = bodyR * Lerp(1f, 0.18f, (float)Math.Pow(u, 1.4f));
                pts[i] = V(x, r * 0.92f, z);
                rad[i] = r;
            }
            c.Bone(SpeciesBones.Root, null, Vector3.Zero);
            c.Bone(SpeciesBones.Body, SpeciesBones.Root, pts[0]);
            var spineBones = new string[n];
            for (int i = 1; i <= 9; i++) c.Bone(SpeciesBones.SpineN(i), i == 1 ? SpeciesBones.Body : SpeciesBones.SpineN(i - 1), pts[i]);
            spineBones[0] = SpeciesBones.Body;
            for (int i = 1; i < n; i++) spineBones[i] = SpeciesBones.SpineN(Math.Min(9, i));
            c.Bone(SpeciesBones.SocketTailTip, SpeciesBones.SpineN(9), pts[n]);
            c.Bone(SpeciesBones.SocketBack, SpeciesBones.SpineN(2), pts[2] + V(0f, rad[2] * 0.95f, 0f));
            c.Bone(SpeciesBones.SocketBelly, SpeciesBones.Body, pts[1] + V(0f, -rad[1] * 0.8f, 0f));

            // ---------------------------------------------------------------- màu
            Surf Scales(Vector3 p, Vector3 nn, float along)
            {
                Vector3 col = main;
                if (c.FormK < 1f)
                {
                    float bandV = (float)Math.Sin(along * 36f);
                    if (coat == 1) col = Vector3.Lerp(col, bandV > 0.2f ? C("#F2F2F2") : C("#2B2B30"), 1f - c.FormK);   // cạp nia: khoang đen trắng
                    if (coat == 4) col = Vector3.Lerp(col, bandV > 0.55f ? C("#F2D04A") : bandV > -0.2f ? C("#D9442B") : C("#1F1B1E"), 1f - c.FormK);   // san hô
                    if (coat == 3) col = Vector3.Lerp(col, Smooth(0.75f, 0.85f, Math.Abs(nn.X)) > 0.5f ? C("#E6E8A8") : col, (1f - c.FormK) * 0.8f);   // sọc dưa
                    if (coat == 0 || coat == 2 || coat == 5)   // hoa văn thoi trên lưng
                    {
                        float diamond = Smooth(0.55f, 0.62f, (float)Math.Abs(Math.Sin(along * 22f)) * Smooth(0.2f, 0.8f, nn.Y) + 0.25f * c.N(p, 10f));
                        col = Vector3.Lerp(col, Vector3.Lerp(main, accent, 0.7f), diamond * 0.8f * (1f - c.FormK));
                    }
                }
                float g = 0f;
                if (c.Is(AdultForm.Fire))   // vảy đen nứt nham thạch
                {
                    float crack = Smooth(0.47f, 0.5f, c.N(p, 26f, 2)) * (1f - Smooth(0.5f, 0.53f, c.N(p, 26f, 2)));
                    col = Vector3.Lerp(col, C("#FF7A1F"), crack);
                    g = crack * c.FormK;
                }
                if (c.Is(AdultForm.Shadow))   // đốm độc xanh lục phát sáng
                {
                    float spot = Smooth(0.68f, 0.72f, c.N(p, 18f, 1)) * Smooth(-0.1f, 0.5f, nn.Y);
                    col = Vector3.Lerp(col, glow, spot);
                    g = spot * c.FormK;
                }
                if (c.Is(AdultForm.Light))
                {
                    float glint = Smooth(0.75f, 0.8f, c.N(p, 30f, 1));
                    col = Vector3.Lerp(col, Vector3.One, glint * 0.5f);
                    g = glint * 0.5f * c.FormK;
                }
                // vảy li ti: nhiễu nhỏ làm sáng tối từng vảy
                col *= 0.9f + 0.2f * Noise.Value(p * 90f);
                Surf f = Skin(col, 0.45f);
                f.Glow = g;
                if (c.Is(AdultForm.Steel)) { f.Metal = 0.45f * c.FormK; f.Gloss = 0.6f; }
                if (c.Is(AdultForm.Light)) { f.Metal = 0.35f * c.FormK; f.Gloss = 0.7f; }
                return f;
            }
            s.Regions.Add((p, nn) => // thân: lưng hoa văn, bụng vảy khoanh sáng
            {
                float along = -p.Z;
                Surf f = Scales(p, nn, along);
                float belly = Smooth(-0.1f, -0.55f, nn.Y);
                Vector3 bellyCol = Vector3.Lerp(second, second * 0.8f, Smooth(0.6f, 0.9f, (float)Math.Abs(Math.Sin(along * 120f))));
                f.Color = Vector3.Lerp(f.Color, bellyCol, belly);
                f.Glow *= 1f - belly;
                return f;
            });
            s.Regions.Add((p, nn) => Skin(second, 0.4f));
            s.Regions.Add((p, nn) => // đầu: mặt trên hoa văn, hàm dưới sáng, miệng cười
            {
                Surf f = Scales(p, nn, 0.3f);
                f.Color = Vector3.Lerp(f.Color, second, Smooth(-0.05f, -0.5f, nn.Y));
                return f;
            });
            s.Regions.Add((p, nn) => Skin(C("#3A2A2E"), 0.3f));   // đường miệng
            s.Regions.Add((p, nn) => // mang bành: mặt trước có hoa văn "mắt kính"
            {
                Surf f = Scales(p, nn, 0.2f);
                f.Color = Vector3.Lerp(f.Color, second, Smooth(0.2f, 0.7f, nn.Z) * 0.6f);
                return f;
            });
            s.Regions.Add((p, nn) => new Surf(Vector3.Lerp(C(c.Form?.Glow ?? "#7FDBFF"), Vector3.One, 0.2f), 0.6f, 0.1f, 0f, 0.35f * c.FormK));   // vây lưng
            s.Regions.Add((p, nn) => Metal(Vector3.Lerp(C("#6E7780"), C("#C9CED2"), Smooth(-0.2f, 0.8f, nn.Y))));   // vảy đá thép
            s.Regions.Add((p, nn) => Lit(glow, 1f));
            s.Regions.Add((p, nn) => Skin(C("#E8667A"), 0.5f));   // lưỡi

            // ---------------------------------------------------------------- thân
            c.Chain(spineBones, pts, rad, RBody, 0.035f);
            for (int i = 0; i < n; i += 2)   // khúc thân phình nhẹ cho mềm mại
                s.Ellipsoid(spineBones[i], RBody, Vector3.Lerp(pts[i], pts[i + 1], 0.5f), V(rad[i] * 1.02f, rad[i] * 0.92f, rad[i] * 1.2f), 0.03f);

            // ---------------------------------------------------------------- cổ + đầu (1 hoặc 2)
            for (int h = 1; h <= heads; h++)
            {
                float hx = heads == 2 ? (h == 1 ? -1f : 1f) * 0.09f : 0f;
                string neckB = SpeciesBones.NeckN(h), headB = SpeciesBones.HeadN(h), jawB = SpeciesBones.JawN(h);
                Vector3 n0 = pts[0] + V(hx * 0.3f, 0f, 0.02f);
                Vector3 n1 = V(hx * 0.8f, neckH * 0.55f, 0.1f);
                Vector3 n2 = V(hx, neckH, 0.13f);
                Vector3 headC = n2 + V(0f, headR * 0.55f, headR * 0.55f);
                c.Bone(neckB, SpeciesBones.Body, n0);
                c.Bone(neckB + "_up", neckB, n1);
                c.Bone(headB, neckB + "_up", n2);
                c.Bone(jawB, headB, headC + V(0f, -headR * 0.28f, -headR * 0.2f));
                if (h == 1)
                {
                    c.Bone(SpeciesBones.SocketMouth, jawB, headC + V(0f, -headR * 0.25f, headR * 0.95f));
                    c.Bone(SpeciesBones.SocketHeadTop, headB, headC + V(0f, headR * 0.85f, 0f));
                    c.Bone(SpeciesBones.SocketChest, neckB + "_up", n1 + V(0f, 0f, bodyR * 0.9f));
                    s.HeadTopY = headC.Y + headR * 1.25f;
                    s.HeadCenter = headC;
                    s.HeadRadius = headR;
                }
                Blob neckSeg = s.Cone(neckB, RBody, n0, n1, bodyR * 0.95f, bodyR * 0.82f, 0.04f);
                if (h == 1) neckSeg.Name = "neck_seg";
                s.Cone(neckB + "_up", RBody, n1, n2, bodyR * 0.82f, bodyR * 0.75f, 0.04f);
                // đầu: tròn to, hơi dẹt, mõm tròn
                Blob skull = s.Ellipsoid(headB, RHead, headC, V(headR * 1.05f, headR * 0.82f, headR * 1.05f), 0.045f);
                if (h == 1) skull.Name = "head_skull";
                s.Ellipsoid(headB, RHead, headC + V(0f, -headR * 0.08f, headR * 0.55f), V(headR * 0.72f, headR * 0.55f, headR * 0.62f), 0.04f);
                s.Ellipsoid(jawB, RHead, headC + V(0f, -headR * 0.38f, headR * 0.35f), V(headR * 0.75f, headR * 0.28f, headR * 0.7f), 0.035f);
                // miệng cười (rãnh nông)
                s.Flat(headB, RMouth, headC + V(-headR * 0.62f, -headR * 0.22f, headR * 0.45f), headC + V(headR * 0.62f, -headR * 0.22f, headR * 0.45f), headR * 0.06f, headR * 0.06f,
                       0.008f, V(0f, 1f, 0f), 0.4f, subtract: true);
                // lưỡi chẻ đôi thè ra
                Vector3 tongue = headC + V(0f, -headR * 0.28f, headR * 1.02f);
                for (int sd = -1; sd <= 1; sd += 2)
                    s.Cone(jawB, RTongue, tongue, tongue + V(sd * headR * 0.12f, -headR * 0.08f, headR * 0.32f), headR * 0.05f, headR * 0.015f, 0.006f);
                if (hood)   // mang bành 2 bên cổ
                    for (int sd = -1; sd <= 1; sd += 2)
                        s.Flat(neckB + "_up", RHood, Vector3.Lerp(n1, n2, 0.35f), Vector3.Lerp(n1, n2, 0.6f) + V(sd * bodyR * 2.3f, -bodyR * 0.2f, -bodyR * 0.3f),
                               bodyR * 0.95f, bodyR * 0.45f, 0.03f, V(0f, 0f, 1f), 0.25f);
                if (c.Is(AdultForm.Light))   // mào vầng sáng sau đầu
                    for (int k = -2; k <= 2; k++)
                    {
                        float a = k * 0.42f;
                        Vector3 b0 = headC + V((float)Math.Sin(a) * headR * 0.4f, headR * 0.55f, -headR * 0.4f);
                        s.Flat(headB, RGlow, b0, b0 + V((float)Math.Sin(a) * headR * 0.45f, headR * (0.55f - Math.Abs(a) * 0.25f), -headR * 0.35f) * c.FormK,
                               headR * 0.1f, headR * 0.02f, 0.012f, V(0f, 0f, 1f), 0.35f);
                    }
                if (c.Is(AdultForm.Steel))   // giáp đá trên trán
                    s.Ellipsoid(headB, RPlate, headC + V(0f, headR * 0.62f, headR * 0.15f), V(headR * 0.58f, headR * 0.2f, headR * 0.62f) * c.FormK, 0.01f);
                float eyeR = headR * 0.3f * (1f + 0.1f * young);
                float pupX = c.Is(AdultForm.Steel) ? 0.1f : young > 0.5f ? 0.18f : 0.09f, pupY = young > 0.5f ? 0.26f : 0.4f;   // rắn lớn: đồng tử khe dọc
                float eyeGlow = c.Is(AdultForm.Steel) || c.Is(AdultForm.Shadow) ? 0.85f * c.FormK : 0f;
                c.Eye(headB, headC, V(-0.6f, 0.22f, 0.77f), eyeR, 0.58f, -1, pupX, pupY, eyeGlow);
                c.Eye(headB, headC, V(0.6f, 0.22f, 0.77f), eyeR, 0.58f, 1, pupX, pupY, eyeGlow);
            }

            // ---------------------------------------------------------------- nét của hệ dọc thân
            if (c.Is(AdultForm.Water))   // vây lưng mỏng chạy dọc thân
                for (int i = 1; i < n - 2; i++)
                    s.Flat(spineBones[i], RFin, pts[i] + V(0f, rad[i] * 0.8f, 0f), pts[i + 1] + V(0f, rad[i + 1] * 0.8f + rad[i] * 1.3f * c.FormK, 0f), rad[i] * 0.35f, rad[i + 1] * 0.12f,
                           0.015f, Vector3.UnitX, 0.22f);
            if (c.Is(AdultForm.Steel))   // vảy đá thép xếp lớp trên lưng
                for (int i = 0; i < n - 2; i++)
                    s.Ellipsoid(spineBones[i], RPlate, Vector3.Lerp(pts[i], pts[i + 1], 0.5f) + V(0f, rad[i] * 0.72f, 0f), V(rad[i] * 0.75f, rad[i] * 0.3f, rad[i] * 0.9f) * c.FormK, 0.008f);
            if (c.Is(AdultForm.Shadow))   // chóp đuôi tan thành khói
                s.Ellipsoid(SpeciesBones.SpineN(9), RGlow, pts[n], V(rad[n] * 1.6f, rad[n] * 1.6f, rad[n] * 1.6f) * c.FormK, 0.01f);
            return s;
        }
    }
}
