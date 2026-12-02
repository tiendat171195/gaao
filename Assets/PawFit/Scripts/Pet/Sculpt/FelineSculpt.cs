using System;
using System.Numerics;
using static PawFit.Pet.SculptCtx;

namespace PawFit.Pet
{
    /// <summary>
    /// Thân da liền họ mèo (Phase 20): Mèo (nhỏ, lanh lẹ, má phúng phính, tai nhọn có hốc hồng, đuôi dựng cong) và Hổ (to, vai u, đầu rộng
    /// có bờm má, tai tròn, chân to bàn to, đuôi dài vằn khoanh). Bộ xương riêng: lưng 3 đốt (hông → giữa → ngực), cổ, đầu, hàm, 2 tai,
    /// chân trước 3 đốt, chân sau 4 đốt (hông → gối → cổ chân → bàn), đuôi 6 đốt + điểm gắn hiệu ứng.
    /// 5 dạng hệ có nét riêng: Lửa (vằn than hồng + chóp đuôi lửa, hổ có bờm lửa), Nước (vây tai + vây đuôi, vằn sóng), Ánh Sáng (đốm sao,
    /// dấu vầng trán), Thép (giáp vai / trán ánh kim, móng thép), Bóng Tối (vân tím phát sáng, đuôi chẻ đôi như khói).
    /// </summary>
    public static class FelineSculpt
    {
        // vùng màu
        private const int RTorso = 0, RBelly = 1, RHead = 2, RMuzzle = 3, RNose = 4, REar = 5, RInnerEar = 6, RLeg = 7, RPaw = 8, RTail = 9,
                          RClaw = 10, RMouth = 11, RFlame = 12, RFin = 13, RPlate = 14, RGem = 15, RTuft = 16;

        public static SculptSpec Build(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            var c = new SculptCtx(dna, stage, form, shape);
            bool tiger = c.Def.Id == Species.Tiger;
            SculptSpec s = c.Spec;
            float young = c.Young;
            if (tiger) s.Cell = 0.0148f;   // hổ to hơn: ô lưới to hơn để số đỉnh ngang mèo

            // ---------------------------------------------------------------- tỉ lệ
            float size = tiger ? 1.08f : 1f;   // hổ to hơn ngay trong lưới (thêm Def.Size ở Unity)
            float legF = (tiger ? 0.19f : 0.165f) * c.LegL * size;
            float bodyLen = (tiger ? 0.56f : 0.4f) * (1f + c.Shape.Slim * 0.08f) * (1f - 0.1f * young) * size;
            float bw = (tiger ? 0.155f : 0.132f) * c.BodyW * size;
            float bh = (tiger ? 0.15f : 0.13f) * (0.6f + c.BodyW * 0.4f) * size;
            float yb = legF + bh * 0.62f;
            float headR = (tiger ? 0.16f : 0.155f) * c.HeadK * size;
            float legR = (tiger ? 0.07f : 0.05f) * c.LegT * size;
            float muscle = c.Fierce;

            // ---------------------------------------------------------------- xương
            Vector3 hip = V(0f, yb, -bodyLen * 0.34f), mid = V(0f, yb + 0.005f, -bodyLen * 0.02f), chest = V(0f, yb + 0.012f, bodyLen * 0.3f);
            Vector3 neck = chest + V(0f, bh * 0.75f, bodyLen * 0.12f);
            Vector3 headC = V(0f, yb + bh * 0.9f + headR * 0.95f, chest.Z + bodyLen * 0.2f + headR * 0.45f);
            c.Bone(SpeciesBones.Root, null, Vector3.Zero);
            c.Bone(SpeciesBones.Body, SpeciesBones.Root, hip);
            c.Bone("waist", SpeciesBones.Body, mid);
            c.Bone(SpeciesBones.Chest, "waist", chest);
            c.Bone(SpeciesBones.Neck, SpeciesBones.Chest, neck);
            c.Bone(SpeciesBones.Head, SpeciesBones.Neck, headC - V(0f, headR * 0.35f, headR * 0.25f));
            Vector3 jawPivot = headC + V(0f, -headR * 0.35f, headR * 0.35f);
            c.Bone(SpeciesBones.Jaw, SpeciesBones.Head, jawPivot);
            c.Bone(SpeciesBones.SocketMouth, SpeciesBones.Jaw, headC + V(0f, -headR * 0.42f, headR * 1.02f));
            c.Bone(SpeciesBones.SocketHeadTop, SpeciesBones.Head, headC + V(0f, headR * 1.05f, 0f));
            c.Bone(SpeciesBones.SocketBack, "waist", mid + V(0f, bh * 1.02f, 0f));
            c.Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, chest + V(0f, -bh * 0.1f, bh * 1.05f));
            c.Bone(SpeciesBones.SocketBelly, "waist", mid - V(0f, bh * 0.95f, 0f));
            s.HeadTopY = headC.Y + headR * (tiger ? 1.15f : 1.5f);
            s.HeadCenter = headC;
            s.HeadRadius = headR;

            // ---------------------------------------------------------------- vùng màu
            float bellyY = yb - bh * 0.2f;
            Vector3 main = c.Main, second = c.Second, accent = c.Accent, dark = c.Dark, glow = c.Glow;
            bool calico = c.Has(VariantFeature.Calico), points = c.Has(VariantFeature.Points), lynx = c.Has(VariantFeature.Mane);
            int coat = c.Variant?.Index ?? 0;   // mèo: 0 mướp (vằn), 1 tam thể, 2 xiêm, 3 mun, 4 tuyết, 5 linh miêu (đốm)
            bool solid = !tiger && (coat == 3 || coat == 4);
            float stripeAmt = tiger ? 1f : solid || calico || points || lynx ? 0f : coat == 0 || c.Dna.Pattern == FurPattern.Stripes ? 0.85f : 0.45f;
            bool spots = !tiger && (lynx || (coat == 0 && c.Dna.Pattern == FurPattern.Spots));
            if (c.Is(AdultForm.Light) || c.Is(AdultForm.Water)) stripeAmt *= 0.55f;

            Surf Coat(Vector3 p, Vector3 n, float pointsK)
            {
                Vector3 col = main;
                if (calico)
                {
                    float a = c.N(p, 7f), b = c.N(p + V(5f, 1f, 3f), 7f);
                    col = a > 0.58f ? C("#E8944A") : b > 0.6f ? C("#3A3438") : C("#F6F1EA");
                    if (c.FormK > 0f) col = Vector3.Lerp(col, main, c.FormK * 0.85f);
                }
                if (points) col = Vector3.Lerp(col, accent, pointsK);
                // vằn / đốm
                float stripe = 0f, edge = 0f;
                if (stripeAmt > 0f)
                {
                    float warp = c.N(p, 5f) * 3.2f;
                    float freq = tiger ? 34f : 40f;
                    float sv = (float)Math.Sin(p.Z * freq + warp + p.Y * 6f);
                    float th = tiger ? 0.55f - 0.25f * c.N(p + V(2f, 0f, 0f), 9f) : 0.62f;
                    stripe = Smooth(th, th + 0.08f, sv) * Smooth(-0.55f, 0.1f, n.Y) * stripeAmt;
                    edge = Smooth(th - 0.18f, th, sv) * (1f - Smooth(th + 0.02f, th + 0.1f, sv)) * Smooth(-0.55f, 0.1f, n.Y) * stripeAmt;
                }
                if (spots)
                {
                    float sp = c.N(p, 16f, 1);
                    stripe = Smooth(0.62f, 0.68f, sp) * Smooth(-0.5f, 0.2f, n.Y);
                }
                Vector3 stripeCol = tiger ? accent : Vector3.Lerp(col, accent, 0.75f);
                col = Vector3.Lerp(col, stripeCol, stripe);
                float g = 0f;
                if (c.Is(AdultForm.Fire)) g = edge * 0.9f * c.FormK;   // vằn than hồng: viền vằn phát sáng
                if (c.Is(AdultForm.Shadow)) g = edge * 0.75f * c.FormK;
                if (c.Is(AdultForm.Light))   // đốm sao nhỏ lấp lánh trên lưng
                {
                    float star = Smooth(0.8f, 0.83f, c.N(p, 34f, 1)) * Smooth(-0.2f, 0.4f, n.Y);
                    col = Vector3.Lerp(col, glow, star);
                    g = Math.Max(g, star * 0.9f * c.FormK);
                }
                if (g > 0f) col = Vector3.Lerp(col, glow, g * 0.8f);
                var surf = Fur(col);
                surf.Glow = g;
                return surf;
            }

            s.Regions.Add((p, n) => // thân: lưng đậm, bụng + ngực sáng
            {
                Surf f = Coat(p, n, 0f);
                float belly = Smooth(-0.1f, -0.65f, n.Y) * Smooth(bellyY + 0.06f, bellyY - 0.04f, p.Y);
                float bib = Smooth(0.3f, 0.8f, n.Z) * Smooth(chest.Z - 0.02f, chest.Z + 0.08f, p.Z) * Smooth(yb + bh * 0.4f, yb - bh * 0.2f, p.Y);
                f.Color = Vector3.Lerp(f.Color, second, Math.Max(belly, bib));
                f.Glow *= 1f - Math.Max(belly, bib);
                f.Color *= 1f - 0.12f * Smooth(0.3f, 0.95f, n.Y);   // lưng sẫm hơn chút
                return f;
            });
            s.Regions.Add((p, n) => Fur(second));   // bụng
            s.Regions.Add((p, n) => // đầu: vằn trán chữ M (mèo mướp / hổ), má sáng
            {
                Surf f = Coat(p, n, points ? 0.25f : 0f);
                Vector3 q = p - headC;
                float cheek = Smooth(-0.1f, -0.6f, n.Y) + (tiger ? Smooth(0.45f, 0.85f, Math.Abs(n.X)) * Smooth(0f, -0.4f, q.Y / headR) : 0f);
                f.Color = Vector3.Lerp(f.Color, second, Math.Min(1f, cheek));
                if (stripeAmt > 0.3f && !calico)   // vằn trán chữ M (chỉ trên trán, không đè lên mắt)
                {
                    float forehead = Smooth(0.2f, 0.6f, n.Z) * Smooth(tiger ? 0.55f : 0.38f, tiger ? 0.75f : 0.58f, q.Y / headR);
                    float m = Smooth(tiger ? 0.86f : 0.78f, tiger ? 0.95f : 0.9f, (float)Math.Abs(Math.Sin(q.X / headR * 9f))) * forehead;
                    if (tiger) m = Math.Max(m, Smooth(0.75f, 0.88f, (float)Math.Abs(Math.Sin(q.Y / headR * 11f))) * Smooth(0.55f, 0.85f, Math.Abs(n.X)) * Smooth(0.1f, -0.2f, q.Z / headR));
                    f.Color = Vector3.Lerp(f.Color, tiger ? accent : Vector3.Lerp(main, accent, 0.75f), m * stripeAmt);
                }
                if (tiger)   // đốm trắng trên mắt
                {
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float brow = Smooth(0.16f, 0.1f, new Vector2(q.X / headR - sd * 0.32f, q.Y / headR - 0.3f).Length()) * Smooth(0.3f, 0.6f, n.Z);
                        f.Color = Vector3.Lerp(f.Color, Vector3.One * 0.96f, brow);
                    }
                }
                if (c.Is(AdultForm.Water))   // dấu trăng khuyết trên trán
                {
                    Vector2 mq = new Vector2(q.X / headR, q.Y / headR - 0.55f);
                    float moon = Smooth(0.22f, 0.18f, mq.Length()) * Smooth(0.12f, 0.16f, (mq - new Vector2(0.07f, 0.05f)).Length()) * Smooth(0.3f, 0.6f, n.Z);
                    f.Color = Vector3.Lerp(f.Color, glow, moon);
                    f.Glow = Math.Max(f.Glow, moon * 0.9f);
                }
                if (c.Is(AdultForm.Light))   // dấu vầng sáng giữa trán
                {
                    float sun = Smooth(0.2f, 0.12f, new Vector2(q.X / headR, q.Y / headR - 0.5f).Length()) * Smooth(0.3f, 0.6f, n.Z);
                    f.Color = Vector3.Lerp(f.Color, glow, sun);
                    f.Glow = Math.Max(f.Glow, sun);
                }
                return f;
            });
            s.Regions.Add((p, n) => // mõm: sáng + miệng chữ "w" nhỏ
            {
                Vector3 col = points ? Vector3.Lerp(second, accent, 0.85f) : tiger ? Vector3.Lerp(second, Vector3.One, 0.4f) : second;
                Vector3 q = (p - headC) / headR;
                float mx = q.X, my = q.Y + 0.47f;
                float wline = -0.07f * (float)Math.Cos(mx * 22f) * Smooth(0.3f, 0.05f, Math.Abs(mx));
                float mouth = Smooth(0.035f, 0.012f, Math.Abs(my - wline)) * Smooth(0.32f, 0.22f, Math.Abs(mx)) * Smooth(0.2f, 0.5f, n.Z);
                float philtrum = Smooth(0.03f, 0.01f, Math.Abs(mx)) * Smooth(-0.46f, -0.4f, q.Y) * Smooth(-0.25f, -0.32f, q.Y) * Smooth(0.4f, 0.7f, n.Z);
                col = Vector3.Lerp(col, C("#3A2A2E"), Math.Max(mouth, philtrum) * 0.9f);
                return Fur(col, 0.6f);
            });
            s.Regions.Add((p, n) => Skin(c.Def.Id == Species.Cat ? C("#E88A9A") : C("#3A2E2E"), 0.45f));   // mũi
            s.Regions.Add((p, n) => // tai: mặt ngoài
            {
                Surf f = Coat(p, n, points ? 0.9f : 0f);
                float tip = Smooth(headC.Y + headR * 0.95f, headC.Y + headR * 1.35f, p.Y) * (c.Dna.EarTipDark / 3f + (lynx ? 0.8f : 0f) + (tiger ? 0.5f : 0f));
                f.Color = Vector3.Lerp(f.Color, tiger ? accent : dark, Math.Min(1f, tip));
                if (tiger) f.Color = Vector3.Lerp(f.Color, Vector3.One, Smooth(0.2f, 0.5f, -n.Z) * 0.6f);   // đốm trắng sau tai hổ
                return f;
            });
            s.Regions.Add((p, n) => Fur(Vector3.Lerp(C("#F2B3AC"), second, 0.3f), 0.4f));   // hốc tai hồng
            s.Regions.Add((p, n) => // chân
            {
                Surf f = Coat(p, n, points ? Smooth(legF * 0.9f, 0.05f, p.Y) : 0f);
                float sock = c.Dna.PawsDark / 3f * Smooth(legF * 0.45f, 0.04f, p.Y);
                f.Color = Vector3.Lerp(f.Color, tiger ? second : dark, sock);
                return f;
            });
            s.Regions.Add((p, n) => // bàn chân: đệm hồng dưới
            {
                Vector3 col = points ? accent : c.Dna.PawsDark > 1 ? dark : tiger ? second : Vector3.Lerp(main, second, 0.5f);
                if (calico) col = C("#F6F1EA");
                col = Vector3.Lerp(col, C("#E89AA3"), Smooth(-0.5f, -0.85f, n.Y));
                return Fur(col, 0.6f);
            });
            s.Regions.Add((p, n) => // đuôi: vằn khoanh, chóp sẫm
            {
                Surf f = Coat(p, n, points ? 1f : 0f);
                float rings = tiger ? Smooth(0.35f, 0.5f, (float)Math.Sin(p.Y * 55f + p.Z * 30f)) : 0f;
                f.Color = Vector3.Lerp(f.Color, accent, rings * 0.9f);
                return f;
            });
            s.Regions.Add((p, n) => c.Is(AdultForm.Steel) ? Metal(C("#D7DEE6")) : Horn(Vector3.Lerp(dark, C("#F2E8DA"), 0.6f)));   // móng
            s.Regions.Add((p, n) => Skin(C("#7A2E3A"), 0.5f));   // trong miệng
            s.Regions.Add((p, n) => // lửa: lõi vàng trắng → cam → đỏ
            {
                float k = Smooth(0f, 1f, Noise.Value(p * 30f));
                Vector3 col = Vector3.Lerp(C("#FFE9A0"), C("#FF6A1F"), k);
                return Lit(col, 1f);
            });
            s.Regions.Add((p, n) => // vây nước: trong mờ, vân sóng
            {
                float w = 0.5f + 0.5f * (float)Math.Sin(p.Y * 80f + p.Z * 50f);
                return new Surf(Vector3.Lerp(C(c.Form?.Glow ?? "#7FDBFF"), Vector3.One, 0.25f * w), 0.6f, 0.1f, 0f, 0.35f * c.FormK);
            });
            s.Regions.Add((p, n) => Metal(Vector3.Lerp(C("#7E8A96"), C("#E9EEF3"), Smooth(-0.2f, 0.7f, n.Y))));   // giáp thép
            s.Regions.Add((p, n) => Lit(glow, 1f));   // ngọc / dấu phát sáng
            s.Regions.Add((p, n) => Fur(dark, 0.8f));   // túm lông chóp tai (linh miêu)

            // ---------------------------------------------------------------- thân
            float chestK = 1f + 0.12f * muscle + (tiger ? 0.08f : 0f);
            s.Ellipsoid(SpeciesBones.Body, RTorso, hip, V(bw * 0.98f, bh * 0.98f, bodyLen * 0.36f), 0.05f).Name = "body_rear";
            s.Ellipsoid("waist", RTorso, mid - V(0f, bh * 0.05f, 0f), V(bw * 0.95f, bh * 0.95f, bodyLen * 0.34f), 0.07f);
            s.Ellipsoid(SpeciesBones.Chest, RTorso, chest, V(bw * 1.04f * chestK, bh * 1.06f * chestK, bodyLen * 0.3f), 0.07f).Name = "chest";
            s.Ellipsoid(SpeciesBones.Chest, RBelly, chest + V(0f, -bh * 0.25f, bh * 0.55f), V(bw * 0.7f, bh * 0.75f, bh * 0.55f), 0.06f);   // ngực xù sáng
            if (tiger || muscle > 0.3f)   // u vai
                for (int side = -1; side <= 1; side += 2)
                    s.Ellipsoid(SpeciesBones.Chest, RTorso, chest + V(side * bw * 0.62f, bh * 0.45f, bodyLen * 0.04f), V(bw * 0.42f, bh * 0.45f, bodyLen * 0.16f) * (1f + muscle * 0.2f), 0.06f);
            // cổ
            s.Cone(SpeciesBones.Neck, RTorso, chest + V(0f, bh * 0.35f, bodyLen * 0.08f), headC + V(0f, -headR * 0.55f, -headR * 0.25f), bh * 0.72f, headR * 0.6f, 0.07f).Name = "neck_seg";

            // ---------------------------------------------------------------- đầu
            float hx = tiger ? 1.2f : 1.06f;
            s.Ellipsoid(SpeciesBones.Head, RHead, headC, V(headR * hx, headR * 0.94f, headR * 0.95f), 0.04f).Name = "head_skull";
            for (int side = -1; side <= 1; side += 2)   // má phúng phính (hổ: bờm má rộng)
                s.Ellipsoid(SpeciesBones.Head, RHead, headC + V(side * headR * (tiger ? 0.62f : 0.5f), -headR * 0.32f, headR * 0.3f),
                            V(headR * (tiger ? 0.55f : 0.48f), headR * 0.42f, headR * 0.45f), 0.05f);
            Vector3 muzzle = headC + V(0f, -headR * 0.38f, headR * (tiger ? 0.78f : 0.74f));
            for (int side = -1; side <= 1; side += 2)
                s.Ellipsoid(SpeciesBones.Head, RMuzzle, muzzle + V(side * headR * (tiger ? 0.2f : 0.17f), 0.01f * headR, 0f),
                            V(headR * 0.24f, headR * 0.2f, headR * 0.22f) * (tiger ? 1.28f : 1f), 0.025f);
            s.Ellipsoid(SpeciesBones.Jaw, RMuzzle, headC + V(0f, -headR * 0.6f, headR * 0.62f), V(headR * 0.22f, headR * 0.13f, headR * 0.2f), 0.03f);   // cằm
            s.Ellipsoid(SpeciesBones.Head, RNose, headC + V(0f, -headR * 0.2f, headR * 0.98f), V(headR * 0.12f, headR * 0.08f, headR * 0.08f), 0.012f);
            if (tiger)   // sống mũi rộng
                s.Ellipsoid(SpeciesBones.Head, RHead, headC + V(0f, -headR * 0.05f, headR * 0.72f), V(headR * 0.28f, headR * 0.2f, headR * 0.3f), 0.05f);
            // hốc mắt nông
            Vector3 eyeDirL = Vector3.Normalize(V(-0.43f, 0.06f, 0.9f)), eyeDirR = Vector3.Normalize(V(0.43f, 0.06f, 0.9f));
            float eyeR = headR * (tiger ? 0.22f : 0.27f) * (1f + 0.12f * young);

            // tai
            foreach (int side in new[] { -1, 1 })
            {
                string eb = side < 0 ? SpeciesBones.EarL : SpeciesBones.EarR;
                Vector3 baseP = headC + V(side * headR * (tiger ? 0.6f : 0.5f), headR * (tiger ? 0.68f : 0.66f), -headR * 0.12f);
                float earLen = headR * (tiger ? 0.33f : 0.62f) * (c.Dna.Ear == EarType.Folded ? 0.7f : 1f) * (1f + 0.1f * young);
                Vector3 up = Vector3.Normalize(V(side * (tiger ? 0.45f : 0.36f), 1f, -0.12f));
                Vector3 tip = baseP + up * earLen;
                if (c.Dna.Ear == EarType.Folded && !tiger) tip = baseP + Vector3.Normalize(V(side * 0.4f, 0.5f, 0.8f)) * earLen;   // tai cụp ra trước
                c.Bone(eb, SpeciesBones.Head, baseP);
                c.Bone(eb + "_tip", eb, tip);
                Vector3 face = Vector3.Normalize(V(side * 0.22f, 0.05f, 1f));
                float earW = headR * (tiger ? 0.34f : 0.36f);
                s.Flat(eb, REar, baseP - up * headR * 0.08f, tip, earW, headR * (tiger ? 0.1f : 0.045f), 0.035f, face, tiger ? 0.5f : 0.38f);
                s.Flat(eb, RInnerEar, baseP + face * earW * 0.42f, Vector3.Lerp(baseP, tip, 0.82f) + face * earW * 0.12f, earW * 0.62f, headR * 0.03f, 0.012f, face, 0.3f, subtract: true);
                if (lynx && !tiger) s.Cone(eb, RTuft, tip, tip + up * headR * 0.22f, headR * 0.035f, headR * 0.01f, 0.01f);   // túm lông linh miêu
                if (c.Is(AdultForm.Water))   // vây tai như vây cá, xòe ra sau
                {
                    Vector3 finA = headC + V(side * headR * 0.88f, headR * 0.05f, -headR * 0.05f), finB = finA + Vector3.Normalize(V(side * 0.7f, 0.45f, -0.6f)) * headR * 0.62f * c.FormK;
                    s.Flat(SpeciesBones.Head, RFin, finA, finB, headR * 0.26f, headR * 0.05f, 0.02f, V(side * 0.3f, 1f, 0.2f), 0.22f);
                }
                if (c.Is(AdultForm.Fire) && !tiger) s.Cone(eb, RFlame, tip - up * earLen * 0.12f, tip + up * headR * 0.16f * c.FormK, headR * 0.05f, headR * 0.012f, 0.02f);   // chóp tai lửa
            }

            // ---------------------------------------------------------------- chân
            float fx = bw * 0.58f, hxp = bw * 0.62f;
            foreach (int side in new[] { -1, 1 })
            {
                // trước: vai → khuỷu → cổ tay → bàn
                string lf = side < 0 ? SpeciesBones.LegFL : SpeciesBones.LegFR;
                Vector3 sh = chest + V(side * fx, -bh * 0.15f, bodyLen * 0.02f);
                Vector3 el = V(side * fx * 1.02f, legF * 0.55f, chest.Z + bodyLen * 0.02f);
                Vector3 wr = V(side * fx * 1.02f, legR * 0.85f, chest.Z + bodyLen * 0.05f);
                c.Bone(lf, SpeciesBones.Chest, sh);
                c.Bone(SpeciesBones.Lower(lf), lf, el);
                c.Bone(SpeciesBones.Foot(lf), SpeciesBones.Lower(lf), wr);
                s.Cone(lf, RLeg, sh, el, legR * 1.25f, legR * 0.95f, 0.05f);
                s.Cone(SpeciesBones.Lower(lf), RLeg, el, wr, legR * 0.95f, legR * 0.82f, 0.035f).Name = lf + "_shin";
                s.Ellipsoid(SpeciesBones.Foot(lf), RPaw, wr + V(0f, -legR * 0.35f, legR * 0.45f), V(legR * 1.05f, legR * 0.62f, legR * 1.25f) * (tiger ? 1.15f : 1f), 0.03f);
                Claws(s, c, SpeciesBones.Foot(lf), wr + V(0f, -legR * 0.45f, legR * 1.5f), legR, tiger);

                // sau: hông (đùi tròn) → gối → cổ chân → bàn
                string lb = side < 0 ? SpeciesBones.LegBL : SpeciesBones.LegBR;
                Vector3 hp = hip + V(side * hxp, -bh * 0.1f, -bodyLen * 0.02f);
                Vector3 kn = V(side * hxp * 1.02f, legF * 0.58f, hip.Z + bodyLen * 0.1f);
                Vector3 hk = V(side * hxp * 1.02f, legF * 0.28f, hip.Z - bodyLen * 0.05f);
                Vector3 ft = V(side * hxp * 1.02f, legR * 0.85f, hip.Z + bodyLen * 0.02f);
                c.Bone(lb, SpeciesBones.Body, hp);
                c.Bone(SpeciesBones.Lower(lb), lb, kn);
                c.Bone(lb + "_hock", SpeciesBones.Lower(lb), hk);
                c.Bone(SpeciesBones.Foot(lb), lb + "_hock", ft);
                s.Ellipsoid(lb, RLeg, hp + V(side * bw * 0.06f, -bh * 0.25f, bodyLen * 0.02f), V(bw * 0.42f, bh * 0.85f, bodyLen * 0.2f) * (1f + 0.1f * c.Shape.Bulk), 0.06f);   // đùi
                s.Cone(SpeciesBones.Lower(lb), RLeg, kn, hk, legR * 1.05f, legR * 0.8f, 0.04f).Name = lb + "_shin";
                s.Cone(lb + "_hock", RLeg, hk, ft, legR * 0.8f, legR * 0.78f, 0.03f);
                s.Ellipsoid(SpeciesBones.Foot(lb), RPaw, ft + V(0f, -legR * 0.35f, legR * 0.45f), V(legR * 1.02f, legR * 0.6f, legR * 1.22f) * (tiger ? 1.15f : 1f), 0.03f);
                Claws(s, c, SpeciesBones.Foot(lb), ft + V(0f, -legR * 0.45f, legR * 1.45f), legR, tiger);
            }

            // ---------------------------------------------------------------- đuôi
            int nt = 6;
            var tb = new string[nt];
            var tp = new Vector3[nt + 1];
            var tr = new float[nt + 1];
            float tailLen = (tiger ? 0.5f : 0.36f) * c.TailL * size;
            float tailR = (tiger ? 0.042f : 0.04f) * (0.8f + 0.2f * c.LegT) * size;
            Vector3 t0 = hip + V(0f, bh * 0.55f, -bodyLen * 0.3f);
            for (int i = 0; i <= nt; i++)
            {
                float u = i / (float)nt;
                // mèo: vươn ra sau rồi dựng lên, chóp cong như dấu hỏi; hổ: buông thấp ra sau, chóp vểnh
                float y = tiger ? -0.15f * (float)Math.Sin(u * Math.PI * 0.9f) + 0.12f * u * u * u : 0.78f * (float)Math.Sin(u * Math.PI * 0.5f) + 0.12f * u * u;
                float z = tiger ? -u : -0.62f * (float)Math.Sin(u * Math.PI * 0.62f) + 0.42f * u * u * u;
                tp[i] = t0 + V(0f, y, z) * tailLen;
                tr[i] = tailR * Lerp(1f, tiger ? 0.75f : 0.72f, u) * (i == nt ? (c.Dna.Tail == TailType.Puff ? 1.4f : 0.85f) : 1f);
                if (i < nt) tb[i] = SpeciesBones.TailN(i);
            }
            for (int i = 0; i < nt; i++) c.Bone(tb[i], i == 0 ? SpeciesBones.Body : tb[i - 1], tp[i]);
            c.Bone(SpeciesBones.SocketTailTip, tb[nt - 1], tp[nt]);
            bool shadowSplit = c.Is(AdultForm.Shadow) && c.FormK >= 1f;
            c.Chain(tb, tp, tr, RTail, 0.03f);
            if (shadowSplit)   // đuôi chẻ đôi như 2 làn khói
            {
                Vector3 dirT = Vector3.Normalize(tp[nt] - tp[nt - 2]);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 a = tp[nt - 1], b = tp[nt] + (dirT + V(side * 0.7f, 0.2f, 0f)) * tailR * 4f;
                    s.Cone(tb[nt - 1], RTail, a, b, tailR * 0.8f, tailR * 0.35f, 0.02f);
                    s.Ellipsoid(tb[nt - 1], RGem, b, V(tailR * 0.45f, tailR * 0.45f, tailR * 0.45f), 0.015f);
                }
            }
            if (c.Is(AdultForm.Fire))   // chóp đuôi là ngọn lửa
            {
                Vector3 dirT = Vector3.Normalize(tp[nt] - tp[nt - 1]);
                Vector3 f0 = tp[nt] - dirT * tailR * 0.4f;
                s.Ellipsoid(tb[nt - 1], RFlame, f0 + dirT * tailR * 0.6f, V(tailR * 1.25f, tailR * 1.25f, tailR * 1.25f) * c.FormK, 0.02f);
                s.Cone(tb[nt - 1], RFlame, f0, f0 + Vector3.Normalize(dirT + V(0f, 1.2f, 0f)) * tailR * 5.5f * c.FormK, tailR * 1.2f, tailR * 0.12f, 0.03f);
                for (int k = -1; k <= 1; k += 2)
                    s.Cone(tb[nt - 1], RFlame, f0, f0 + Vector3.Normalize(dirT + V(k * 0.8f, 1f, 0f)) * tailR * 3.6f * c.FormK, tailR * 0.75f, tailR * 0.1f, 0.025f);
            }
            if (c.Is(AdultForm.Water))   // vây dọc đuôi (dẹt theo bề ngang) + chóp đuôi xòe như đuôi cá
            {
                Vector3 dirT = Vector3.Normalize(tp[nt] - tp[nt - 1]);
                s.Flat(tb[nt - 2], RFin, tp[nt - 3], tp[nt - 1] + V(0f, 0f, -tailR * 2.2f), tailR * 0.4f, tailR * 1.6f, 0.02f, V(1f, 0f, 0f), 0.2f);
                s.Flat(tb[nt - 1], RFin, tp[nt], tp[nt] + Vector3.Normalize(dirT + V(0f, 0.3f, -0.6f)) * tailR * 3.4f * c.FormK, tailR * 0.9f, tailR * 1.9f, 0.02f, V(1f, 0f, 0f), 0.2f);
            }

            // ---------------------------------------------------------------- nét của hệ trên thân
            if (c.Is(AdultForm.Fire) && tiger)   // bờm lửa trên vai
                for (int k = 0; k < 5; k++)
                {
                    float a = (k - 2) * 0.32f;
                    Vector3 b0 = chest + V((float)Math.Sin(a) * bw * 0.7f, bh * 0.85f, bodyLen * 0.05f - Math.Abs(a) * 0.05f);
                    s.Cone(SpeciesBones.Chest, RFlame, b0, b0 + V((float)Math.Sin(a) * 0.04f, bh * (0.75f - Math.Abs(a) * 0.4f), -0.03f) * c.FormK, bh * 0.22f, bh * 0.03f, 0.03f);
                }
            if (c.Is(AdultForm.Steel))   // giáp vai + giáp trán ánh kim
            {
                for (int side = -1; side <= 1; side += 2)
                    s.Ellipsoid(SpeciesBones.Chest, RPlate, chest + V(side * bw * 0.82f, bh * 0.58f, bodyLen * 0.02f), V(bw * 0.46f, bh * 0.36f, bodyLen * 0.22f) * c.FormK, 0.01f,
                                Rot(V(0f, 0f, 1f), side * 28f));
                s.Ellipsoid(SpeciesBones.Head, RPlate, headC + V(0f, headR * 0.6f, headR * 0.45f), V(headR * 0.36f, headR * 0.16f, headR * 0.32f) * c.FormK, 0.01f, Rot(V(1f, 0f, 0f), -30f));
                s.Ellipsoid("waist", RPlate, mid + V(0f, bh * 0.9f, 0f), V(bw * 0.55f, bh * 0.22f, bodyLen * 0.25f) * c.FormK, 0.012f);
            }
            if (c.Is(AdultForm.Light))   // ngọc giữa trán
                s.Ellipsoid(SpeciesBones.Head, RGem, headC + V(0f, headR * 0.5f, headR * 0.86f), V(headR * 0.1f, headR * 0.1f, headR * 0.06f) * c.FormK, 0.008f);
            if (c.Has(VariantFeature.SaberTeeth))   // 2 răng nanh kiếm thò xuống khỏi mõm
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 a = headC + V(side * headR * 0.2f, -headR * 0.5f, headR * 0.86f);
                    s.Flat(SpeciesBones.Head, RClaw, a, a + V(side * headR * 0.02f, -headR * 0.42f * (1f - 0.5f * young), headR * 0.04f), headR * 0.06f, headR * 0.015f, 0.01f, V(0f, 0f, 1f), 0.55f);
                }
            if (lynx || tiger)   // bờm má / cổ
                for (int side = -1; side <= 1; side += 2)
                    s.Cone(SpeciesBones.Head, RHead, headC + V(side * headR * 0.8f, -headR * 0.45f, headR * 0.05f), headC + V(side * headR * (tiger ? 1.32f : 1.18f), -headR * 0.75f, -headR * 0.18f),
                           headR * (tiger ? 0.3f : 0.24f), headR * 0.05f, 0.05f);

            // ---------------------------------------------------------------- mắt
            float pupilX = tiger ? 0.17f : 0.09f, pupilY = tiger ? 0.22f : 0.38f;   // mèo: đồng tử khe dọc
            if (young > 0.5f && !tiger) { pupilX = 0.16f; pupilY = 0.3f; }   // mèo con: đồng tử tròn to
            float eyeGlow = c.Is(AdultForm.Shadow) || c.Is(AdultForm.Light) ? 0.8f * c.FormK : 0f;
            c.Eye(SpeciesBones.Head, headC, eyeDirL, eyeR, 0.6f, -1, pupilX, pupilY, eyeGlow);
            c.Eye(SpeciesBones.Head, headC, eyeDirR, eyeR, 0.6f, 1, pupilX, pupilY, eyeGlow);
            return s;
        }

        /// <summary>4 móng nhỏ ở mũi bàn chân (thép: móng dài ánh kim).</summary>
        private static void Claws(SculptSpec s, SculptCtx c, string bone, Vector3 front, float legR, bool tiger)
        {
            float len = legR * (c.Is(AdultForm.Steel) ? 0.55f : tiger ? 0.35f : 0.25f) * (0.6f + 0.4f * (1f - c.Young)) * (1f + 0.4f * c.Fierce);
            for (int k = 0; k < 4; k++)
            {
                float x = (k - 1.5f) * legR * 0.42f;
                Vector3 a = front + V(x, legR * 0.05f, -legR * 0.15f);
                s.Cone(bone, 10, a, a + V(x * 0.15f, -legR * 0.18f, len), legR * 0.11f, legR * 0.03f, 0.006f);
            }
        }
    }
}
