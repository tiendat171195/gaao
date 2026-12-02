using System;
using System.Numerics;
using static PawFit.Pet.SculptCtx;

namespace PawFit.Pet
{
    /// <summary>
    /// Thân da liền loài Chim (Phase 20): dáng chibi tròn như cục bông, đầu hòa vào thân, mỏ ngắn, má hồng, 2 cánh khép bên hông có lông chính
    /// (xương cánh: vai → cẳng cánh → chóp, đập cánh / dang cánh bằng xoay xương), đuôi xòe nhiều lông, chân mảnh 4 ngón.
    /// 5 dạng hệ: Lửa (mào + đuôi lửa), Nước (lông bói cá xanh biếc, mào giọt nước, đầu cánh đọng băng), Ánh Sáng (vương miện lông sáng + đuôi dài lấp lánh),
    /// Thép (lông như lá thép ánh kim, mào lưỡi dao), Bóng Tối (lông trời đêm lấm tấm sao, mắt sáng, đuôi khói).
    /// </summary>
    public static class BirdSculpt
    {
        private const int RBody = 0, RBelly = 1, RHead = 2, RBeak = 3, RCheek = 4, RWing = 5, RFeather = 6, RTail = 7, RLeg = 8, RCrest = 9, RFlame = 10,
                          RGlow = 11, RMetal = 12;

        public static SculptSpec Build(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            var c = new SculptCtx(dna, stage, form, shape);
            SculptSpec s = c.Spec;
            s.Cell = 0.0105f;   // chim nhỏ: ô lưới nhỏ hơn cho mỏ, chân, lông chính rõ nét
            float young = c.Young;
            Vector3 main = c.Main, second = c.Second, accent = c.Accent, glow = c.Glow;
            int coat = c.Variant?.Index ?? 0;   // 0 sẻ (vằn nâu), 1 chim sâu, 2 bói cá, 3 vàng anh, 4 chim ruồi (ánh cầu vồng), 5 thiên đường (đuôi dài)
            bool paradise = c.Has(VariantFeature.Phoenix);

            // ---------------------------------------------------------------- tỉ lệ
            float bodyR = 0.13f * c.BodyW * (1f + 0.06f * young);
            float legH = 0.085f * c.LegL;
            float yb = legH + bodyR * 0.95f;
            float headR = 0.105f * c.HeadK;
            Vector3 body = V(0f, yb, 0f);
            Vector3 headC = V(0f, yb + bodyR * 0.82f + headR * 0.45f, bodyR * 0.42f);
            Vector3 chest = V(0f, yb + bodyR * 0.25f, bodyR * 0.35f);

            // ---------------------------------------------------------------- xương
            c.Bone(SpeciesBones.Root, null, Vector3.Zero);
            c.Bone(SpeciesBones.Body, SpeciesBones.Root, body);
            c.Bone(SpeciesBones.Chest, SpeciesBones.Body, chest);
            c.Bone(SpeciesBones.Neck, SpeciesBones.Chest, headC - V(0f, headR * 0.8f, headR * 0.15f));
            c.Bone(SpeciesBones.Head, SpeciesBones.Neck, headC - V(0f, headR * 0.3f, 0f));
            Vector3 beakBase = headC + V(0f, -headR * 0.12f, headR * 0.9f);
            c.Bone(SpeciesBones.Jaw, SpeciesBones.Head, beakBase + V(0f, -headR * 0.08f, -headR * 0.05f));
            c.Bone(SpeciesBones.SocketMouth, SpeciesBones.Head, beakBase + V(0f, -headR * 0.05f, headR * 0.42f));
            c.Bone(SpeciesBones.SocketHeadTop, SpeciesBones.Head, headC + V(0f, headR * 1.05f, 0f));
            c.Bone(SpeciesBones.SocketBack, SpeciesBones.Body, body + V(0f, bodyR * 0.95f, -bodyR * 0.2f));
            c.Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, chest + V(0f, -bodyR * 0.15f, bodyR * 0.75f));
            c.Bone(SpeciesBones.SocketBelly, SpeciesBones.Body, body - V(0f, bodyR * 0.9f, 0f));
            s.HeadTopY = headC.Y + headR * 1.4f;
            s.HeadCenter = headC;
            s.HeadRadius = headR;

            // ---------------------------------------------------------------- màu
            Vector3 legCol = c.Is(AdultForm.Steel) ? C("#9AA6B2") : coat == 2 ? C("#E8603C") : C("#E8A25A");
            Surf Plumage(Vector3 p, Vector3 n, bool wing)
            {
                Vector3 col = main;
                if (coat == 0 && c.FormK < 1f)   // chim sẻ: vằn nâu đen trên lưng / cánh
                {
                    float streak = Smooth(0.6f, 0.7f, c.N(p * V(3f, 1f, 1f), 14f)) * Smooth(-0.1f, 0.4f, n.Y);
                    col = Vector3.Lerp(col, C("#3A2A20"), streak * 0.85f * (1f - c.FormK));
                }
                if (coat == 4 && c.FormK < 1f)   // chim ruồi: ánh cầu vồng theo góc
                    col = Vector3.Lerp(col, Vector3.Lerp(C("#3FBF9B"), C("#5B7BEA"), 0.5f + 0.5f * n.X), 0.5f * (1f - c.FormK));
                if (wing)   // vạch cánh sáng
                {
                    float bar = Smooth(0.82f, 0.9f, (float)Math.Sin(p.Z * 60f + p.Y * 20f)) * 0.6f;
                    col = Vector3.Lerp(col, Vector3.Lerp(second, Vector3.One, 0.4f), bar);
                }
                float g = 0f;
                if (c.Is(AdultForm.Shadow))   // lấm tấm sao
                {
                    float star = Smooth(0.82f, 0.85f, c.N(p, 40f, 1));
                    col = Vector3.Lerp(col, glow, star);
                    g = star * c.FormK;
                }
                if (c.Is(AdultForm.Water))   // đầu lông đọng sương băng
                {
                    float frost = Smooth(0.7f, 0.8f, c.N(p, 30f, 1)) * Smooth(0.2f, 0.7f, n.Y);
                    col = Vector3.Lerp(col, C("#E9FBFF"), frost * 0.7f);
                }
                Surf f = Fur(col, 0.8f);
                f.Glow = g;
                if (c.Is(AdultForm.Steel)) { f.Metal = 0.55f * c.FormK; f.Gloss = 0.55f; f.Fuzz = 0.2f; }
                return f;
            }
            s.Regions.Add((p, n) => // thân: lưng đậm, bụng sáng
            {
                Surf f = Plumage(p, n, false);
                float belly = Smooth(0.15f, -0.45f, n.Y) * Smooth(-0.2f, 0.5f, n.Z + 0.3f);
                f.Color = Vector3.Lerp(f.Color, second, belly);
                return f;
            });
            s.Regions.Add((p, n) => Fur(second, 0.8f));
            s.Regions.Add((p, n) => // đầu: chỏm đậm, mặt sáng, vệt mắt
            {
                Surf f = Plumage(p, n, false);
                Vector3 q = (p - headC) / headR;
                float face = Smooth(0.1f, 0.6f, n.Z) * Smooth(0.35f, -0.2f, q.Y);
                f.Color = Vector3.Lerp(f.Color, Vector3.Lerp(second, Vector3.One, 0.35f), face * 0.85f);
                if (coat == 0 && c.FormK < 1f) f.Color = Vector3.Lerp(f.Color, C("#2B2420"), Smooth(0.12f, 0.05f, Math.Abs(q.Y + 0.42f)) * Smooth(0.3f, 0.6f, n.Z) * Smooth(0.35f, 0.1f, Math.Abs(q.X)) * (1f - c.FormK));   // yếm đen chim sẻ
                return f;
            });
            s.Regions.Add((p, n) => // mỏ: gốc đậm → chóp sáng, bóng
            {
                Vector3 col = c.Is(AdultForm.Steel) ? C("#C9D1D9") : c.Is(AdultForm.Shadow) ? C("#4A4458") : coat == 2 ? C("#2B2B30") : C("#F2B03A");
                return c.Is(AdultForm.Steel) ? Metal(col) : Horn(col);
            });
            s.Regions.Add((p, n) => Fur(Vector3.Lerp(C("#F49AA8"), second, 0.35f), 0.6f));   // má hồng
            s.Regions.Add((p, n) => Plumage(p, n, true));   // cánh
            s.Regions.Add((p, n) => // lông chính cánh: đậm, viền sáng
            {
                Surf f = Plumage(p, n, true);
                f.Color = Vector3.Lerp(f.Color, accent, 0.45f);
                if (c.Is(AdultForm.Fire)) { f.Color = Vector3.Lerp(f.Color, C("#FFB347"), 0.6f); f.Glow = 0.35f * c.FormK; }
                if (c.Is(AdultForm.Light)) { f.Color = Vector3.Lerp(f.Color, glow, 0.5f); f.Glow = 0.3f * c.FormK; }
                return f;
            });
            s.Regions.Add((p, n) => // đuôi
            {
                Surf f = Plumage(p, n, true);
                f.Color = Vector3.Lerp(f.Color, accent, 0.3f);
                if (paradise) f.Color = Vector3.Lerp(f.Color, C("#3B5BDB"), 0.5f);
                if (c.Is(AdultForm.Light)) { f.Color = Vector3.Lerp(f.Color, glow, 0.55f); f.Glow = 0.5f * c.FormK; }
                return f;
            });
            s.Regions.Add((p, n) => c.Is(AdultForm.Steel) ? Metal(legCol) : Skin(legCol, 0.3f));   // chân
            s.Regions.Add((p, n) => c.Is(AdultForm.Steel) ? Metal(C("#DCE3EA")) : Fur(Vector3.Lerp(main, accent, 0.55f), 0.7f));   // mào
            s.Regions.Add((p, n) =>
            {
                float k = Smooth(0f, 1f, Noise.Value(p * 34f));
                return Lit(Vector3.Lerp(C("#FFE9A0"), C("#FF5A1F"), k), 1f);
            });
            s.Regions.Add((p, n) => Lit(glow, 0.9f));
            s.Regions.Add((p, n) => Metal(C("#C6CFD8")));

            // ---------------------------------------------------------------- thân + đầu (hòa thành cục bông tròn)
            s.Ellipsoid(SpeciesBones.Body, RBody, body, V(bodyR * 0.96f, bodyR * 0.92f, bodyR * 1.06f), 0.05f).Name = "body";
            s.Ellipsoid(SpeciesBones.Chest, RBelly, chest + V(0f, -bodyR * 0.25f, bodyR * 0.2f), V(bodyR * 0.82f, bodyR * 0.75f, bodyR * 0.75f), 0.06f).Name = "breast";
            s.Ellipsoid(SpeciesBones.Head, RHead, headC, V(headR * 1.02f, headR * 0.98f, headR), 0.075f).Name = "head_skull";
            for (int side = -1; side <= 1; side += 2)
                s.Ellipsoid(SpeciesBones.Head, RCheek, headC + V(side * headR * 0.62f, -headR * 0.28f, headR * 0.5f), V(headR * 0.22f, headR * 0.18f, headR * 0.14f), 0.02f);

            // mỏ: trên (đầu) + dưới (hàm)
            float beakL = headR * (0.42f + 0.1f * (1f - young)) * (c.Dna.Mouth == 2 ? 1.3f : 1f);
            Vector3 tipB = beakBase + V(0f, -headR * 0.12f, beakL);
            s.Flat(SpeciesBones.Head, RBeak, beakBase + V(0f, headR * 0.02f, -headR * 0.05f), tipB, headR * 0.2f, headR * 0.02f, 0.015f, V(0f, 1f, 0f), 0.62f);
            s.Flat(SpeciesBones.Jaw, RBeak, beakBase + V(0f, -headR * 0.06f, -headR * 0.05f), Vector3.Lerp(beakBase, tipB, 0.7f) + V(0f, -headR * 0.03f, 0f), headR * 0.13f, headR * 0.02f, 0.012f,
                   V(0f, 1f, 0f), 0.5f);

            // mào trên đầu theo hệ
            Vector3 crown = headC + V(0f, headR * 0.92f, -headR * 0.05f);
            int crestN = c.Is(AdultForm.Light) ? 5 : 3;
            for (int k = 0; k < crestN; k++)
            {
                float a = (k - (crestN - 1) * 0.5f) * (c.Is(AdultForm.Light) ? 0.45f : 0.35f);
                Vector3 dir = Vector3.Normalize(V((float)Math.Sin(a) * 0.5f, 1f, -0.55f - Math.Abs(a) * 0.2f));
                float len = headR * (0.35f + 0.25f * c.FormK) * (1f - Math.Abs(a) * 0.4f) * (c.Is(AdultForm.Steel) ? 1.2f : 1f);
                int region = c.Is(AdultForm.Fire) ? RFlame : c.Is(AdultForm.Light) ? RGlow : RCrest;
                s.Flat(SpeciesBones.Head, region, crown + V((float)Math.Sin(a) * headR * 0.2f, 0f, 0f), crown + dir * len, headR * 0.09f, headR * 0.015f, 0.015f, V(1f, 0f, 0f), 0.4f);
            }

            // ---------------------------------------------------------------- cánh (khép bên hông) + lông chính
            foreach (int side in new[] { -1, 1 })
            {
                string w = side < 0 ? SpeciesBones.WingL : SpeciesBones.WingR;
                Vector3 sh = body + V(side * bodyR * 0.72f, bodyR * 0.42f, bodyR * 0.25f);
                Vector3 tip = body + V(side * bodyR * 0.88f, bodyR * 0.08f, -bodyR * 1.05f);
                c.Bone(w, SpeciesBones.Body, sh);
                c.Bone(SpeciesBones.Tip(w), w, tip);
                // cánh = khối dẹt (mặt dẹt hướng ra ngoài) từ vai ra sau
                s.Flat(w, RWing, sh, Vector3.Lerp(sh, tip, 0.85f), bodyR * 0.5f, bodyR * 0.34f, 0.03f, V(side, 0.15f, 0f), 0.32f).Name = w + "_panel";
                for (int k = 0; k < 3; k++)   // 3 lông chính tỏa ra ở chóp
                {
                    Vector3 a = Vector3.Lerp(sh, tip, 0.55f + k * 0.12f) + V(0f, -bodyR * 0.05f * k, 0f);
                    Vector3 b = tip + V(side * bodyR * 0.04f * k, -bodyR * (0.1f + 0.12f * k), -bodyR * (0.35f - 0.08f * k));
                    s.Flat(SpeciesBones.Tip(w), RFeather, a, b, bodyR * 0.2f, bodyR * 0.05f, 0.012f, V(side, 0.2f, 0f), 0.3f);
                }
                if (c.Is(AdultForm.Fire))   // đầu cánh lửa
                    s.Cone(SpeciesBones.Tip(w), RFlame, tip, tip + V(side * bodyR * 0.1f, bodyR * 0.35f, -bodyR * 0.45f) * c.FormK, bodyR * 0.12f, bodyR * 0.02f, 0.02f);
            }

            // ---------------------------------------------------------------- đuôi xòe
            Vector3 tail0 = body + V(0f, bodyR * 0.2f, -bodyR * 0.85f);
            c.Bone(SpeciesBones.TailN(0), SpeciesBones.Body, tail0);
            int nf = paradise || c.Is(AdultForm.Light) ? 5 : 3;
            float tailLen = bodyR * (paradise ? 2.4f : c.Is(AdultForm.Light) ? 1.9f : 1.1f) * c.TailL;
            Vector3 tailTip = tail0;
            for (int k = 0; k < nf; k++)
            {
                float a = (k - (nf - 1) * 0.5f) * 0.28f;
                Vector3 dir = Vector3.Normalize(V((float)Math.Sin(a), 0.55f, -1f));
                float len = tailLen * (1f - Math.Abs(a) * 0.35f);
                Vector3 b = tail0 + dir * len;
                if (k == nf / 2) tailTip = b;
                s.Flat(SpeciesBones.TailN(0), c.Is(AdultForm.Fire) && k == nf / 2 ? RFlame : RTail, tail0, b, bodyR * 0.16f, bodyR * (paradise ? 0.1f : 0.07f), 0.015f,
                       V(0f, 1f, 0.3f), 0.28f);
            }
            if (c.Is(AdultForm.Shadow))   // đuôi khói tím
                s.Cone(SpeciesBones.TailN(0), RGlow, tail0, tailTip + V(0f, bodyR * 0.3f, -bodyR * 0.2f), bodyR * 0.08f, bodyR * 0.03f, 0.02f);
            c.Bone(SpeciesBones.SocketTailTip, SpeciesBones.TailN(0), tailTip);

            // ---------------------------------------------------------------- chân mảnh + 4 ngón
            foreach (int side in new[] { -1, 1 })
            {
                string l = side < 0 ? SpeciesBones.LegL : SpeciesBones.LegR;
                Vector3 hip = body + V(side * bodyR * 0.35f, -bodyR * 0.55f, -bodyR * 0.05f);
                Vector3 knee = V(side * bodyR * 0.36f, legH * 0.62f, bodyR * 0.02f);
                Vector3 ankle = V(side * bodyR * 0.36f, legH * 0.18f, bodyR * 0.05f);
                c.Bone(l, SpeciesBones.Body, hip);
                c.Bone(SpeciesBones.Lower(l), l, knee);
                c.Bone(SpeciesBones.Foot(l), SpeciesBones.Lower(l), ankle);
                s.Ellipsoid(l, RBody, hip + V(0f, -bodyR * 0.08f, 0f), V(bodyR * 0.22f, bodyR * 0.25f, bodyR * 0.22f), 0.03f);   // "quần" lông đùi
                float lr = bodyR * 0.07f * c.LegT;
                s.Cone(SpeciesBones.Lower(l), RLeg, knee, ankle, lr, lr * 0.9f, 0.01f).Name = l + "_shin";
                for (int t = -1; t <= 1; t++)   // 3 ngón trước + 1 ngón sau
                {
                    Vector3 toe = ankle + V(t * bodyR * 0.16f, -legH * 0.15f, bodyR * 0.3f);
                    s.Cone(SpeciesBones.Foot(l), RLeg, ankle, toe, lr * 0.85f, lr * 0.5f, 0.008f);
                }
                s.Cone(SpeciesBones.Foot(l), RLeg, ankle, ankle + V(0f, -legH * 0.15f, -bodyR * 0.2f), lr * 0.8f, lr * 0.45f, 0.008f);
            }

            // ---------------------------------------------------------------- mắt
            float eyeR = headR * 0.29f * (1f + 0.12f * young);
            float eyeGlow = c.Is(AdultForm.Shadow) || c.Is(AdultForm.Light) ? 0.8f * c.FormK : 0f;
            c.Eye(SpeciesBones.Head, headC, V(-0.62f, 0.12f, 0.78f), eyeR, 0.62f, -1, 0.2f, 0.24f, eyeGlow);
            c.Eye(SpeciesBones.Head, headC, V(0.62f, 0.12f, 0.78f), eyeR, 0.62f, 1, 0.2f, 0.24f, eyeGlow);
            return s;
        }
    }
}
