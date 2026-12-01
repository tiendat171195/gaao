using System;
using System.Numerics;

namespace PawFit.Pet
{
    public static partial class BlueprintBuilder
    {
        private sealed partial class Ctx
        {
            // ================================================================ chim (gà, chim sẻ, đại bàng; 1–3 đầu)

            public void Bird()
            {
                bool chicken = _def.Id == Species.Chicken, eagle = _def.Id == Species.Eagle;
                float legUp = (chicken ? 0.1f : eagle ? 0.09f : 0.06f) * _legL, legLo = (chicken ? 0.1f : eagle ? 0.08f : 0.06f) * _legL;
                float bw = (chicken ? 0.38f : eagle ? 0.4f : 0.3f) * _bodyW;
                float bh = (chicken ? 0.38f : eagle ? 0.36f : 0.3f) * (0.5f + _bodyW * 0.5f);
                float bl = (chicken ? 0.42f : eagle ? 0.5f : 0.36f) * (1f + _s.Slim * 0.1f) * (1f - 0.1f * _young);
                float legTop = legUp + legLo + 0.02f;
                Bone(SpeciesBones.Root, null, 0f, 0f, 0f);
                Bone(SpeciesBones.Body, SpeciesBones.Root, 0f, legTop + bh * 0.38f, 0f);
                Bone(SpeciesBones.Chest, SpeciesBones.Body, 0f, bh * 0.12f, bl * 0.22f);
                Bone(SpeciesBones.SocketBack, SpeciesBones.Body, 0f, bh * 0.48f, 0f);
                Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, 0f, 0f, bl * 0.3f);
                Bone(SpeciesBones.SocketBelly, SpeciesBones.Body, 0f, -bh * 0.45f, 0f);
                P(SpeciesBones.Body, PartShape.Sphere, 0f, 0f, 0f, bw, bh, bl, ColorSlot.Main, -8f, 0f, 0f, "body");
                P(SpeciesBones.Chest, PartShape.Sphere, 0f, -bh * 0.05f, bl * 0.1f, bw * 0.82f * (1f + 0.12f * _s.Muscle), bh * 0.78f, bl * 0.55f,
                  eagle ? ColorSlot.Main : ColorSlot.Second, name: "breast");
                if (Has(VariantFeature.Silkie))
                    for (int i = 0; i < 6; i++)
                    {
                        float a = (float)(i / 6.0 * Math.PI * 2);
                        P(SpeciesBones.Body, PartShape.Sphere, (float)Math.Cos(a) * bw * 0.4f, bh * 0.2f + (float)Math.Sin(a) * bh * 0.2f, (i % 3 - 1) * bl * 0.2f,
                          bw * 0.4f, bh * 0.4f, bw * 0.4f, ColorSlot.Main, name: "fluff" + i);
                    }

                // đầu: 1 đầu giữa; 2 đầu chẻ đôi; 3 đầu kiểu đinh ba (đầu giữa cao + to, 2 đầu phụ tỏa ra và ngoảnh ra ngoài)
                float hs0 = (chicken ? 0.4f : eagle ? 0.42f : 0.38f) * _headK, lay = hs0 / 0.42f;
                for (int n = 1; n <= B.Heads; n++)
                {
                    string neck = SpeciesBones.NeckN(n), head = SpeciesBones.HeadN(n), jaw = SpeciesBones.JawN(n), sfx = n == 1 ? "" : "_" + n;
                    float side = B.Heads == 1 ? 0f : B.Heads == 2 ? (n == 1 ? -1f : 1f) : (n - 2);
                    bool middle = B.Heads == 3 && n == 2;
                    float hs = hs0 * (B.Heads == 1 || middle ? 1f : B.Heads == 2 ? 0.9f : 0.8f);
                    Vector3 nb, ho;
                    if (B.Heads == 3)
                    {
                        nb = middle ? new Vector3(0f, bh * 0.36f, bl * 0.1f) : new Vector3(side * bw * 0.32f, bh * 0.26f, bl * 0.04f);
                        ho = middle ? new Vector3(0f, 0.2f * lay, 0.05f) : new Vector3(side * 0.23f * lay, 0.08f * lay, 0.02f);
                    }
                    else if (B.Heads == 2)
                    {
                        nb = new Vector3(side * bw * 0.26f, bh * 0.3f, bl * 0.06f);
                        ho = new Vector3(side * 0.14f * lay, 0.13f * lay, 0.03f);
                    }
                    else
                    {
                        nb = new Vector3(0f, bh * 0.32f, bl * 0.08f);
                        ho = new Vector3(0f, 0.12f + (eagle ? 0.02f : 0f), 0.04f);
                    }
                    Bone(neck, SpeciesBones.Chest, nb.X, nb.Y, nb.Z);
                    Bone(head, neck, ho.X, ho.Y, ho.Z);
                    int boneStart = B.Bones.Count, partStart = B.Parts.Count;
                    Bone(jaw, head, 0f, -hs * 0.06f, hs * 0.42f);
                    if (B.Heads > 1) Link(neck, ho, 0.12f * (1f + 0.25f * _fierce), ColorSlot.Main, neck + "_seg");
                    else P(neck, PartShape.Sphere, 0f, 0.04f, 0f, 0.16f * (1f + 0.3f * _fierce), 0.2f, 0.16f, ColorSlot.Main, name: neck + "_ball");
                    var skull = new Ell(head, Vector3.Zero, new Vector3(hs, hs * 0.94f, hs));
                    P(head, PartShape.Sphere, skull.C, skull.R * 2f, Vector3.Zero, eagle ? ColorSlot.Second : ColorSlot.Main, head + "_skull");   // đại bàng đầu trắng
                    Eyes(head, sfx, hs, skull, new Vector3(0.6f, 0.2f, 0.78f), 1f, !eagle);   // đại bàng có mày gồ riêng
                    if (eagle)   // mày gồ: mặt luôn "ngầu"
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            Decal(skull, new Vector3(s2 * 0.52f, 0.48f, 0.7f), hs * 0.34f, hs * 0.08f, hs * 0.03f, ColorSlot.Dark, head + "_brow" + (s2 < 0 ? "_l" : "_r"),
                                  new Vector3(s2 * 0.45f, -0.9f, 0f));
                    Beak(head, jaw, hs, eagle);
                    if (chicken) Comb(head, hs);
                    else Crest(head, hs);
                    if (n == 1)
                    {
                        Bone(SpeciesBones.SocketMouth, head, 0f, -hs * 0.05f, hs * 0.72f);
                        Bone(SpeciesBones.SocketHeadTop, head, 0f, hs * 0.55f, 0f);
                        _hs = hs;
                        _skull = skull;
                    }
                    if (side != 0f) YawGroup(head, boneStart, partStart, side * (B.Heads == 3 ? 30f : 20f));
                }

                // 2 cánh khép dọc thân lúc đứng yên (bay: xương cánh xoay xoè ra) — mảng cánh + lông cánh ở chóp
                float span = (chicken ? 0.22f : eagle ? 0.42f : 0.3f) * (1f + 0.25f * (1f - _young)) * (_d.Wing == 2 ? 1.15f : 1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    string wing = side < 0 ? SpeciesBones.WingL : SpeciesBones.WingR, tip = SpeciesBones.Tip(wing);
                    Bone(wing, SpeciesBones.Body, side * bw * 0.44f, bh * 0.14f, bl * 0.16f);
                    Bone(tip, wing, side * 0.02f, -bh * 0.05f, -span * 0.55f);
                    P(wing, PartShape.Sphere, side * 0.02f, -bh * 0.04f, -span * 0.25f, 0.07f, bh * 0.64f, span * 0.76f, ColorSlot.Main, -6f, 0f, 0f, wing + "_panel");
                    int feathers = _d.Wing == 3 ? 3 : 4;
                    for (int f = 0; f < feathers; f++)
                    {
                        float k = f / (float)(feathers - 1);
                        float flen = span * (_d.Wing == 1 ? 0.62f : 0.48f) * (0.75f + 0.25f * k);
                        bool fire = Has(VariantFeature.FlameWings) && f >= feathers - 2;
                        P(tip, PartShape.Capsule, side * 0.01f, -bh * 0.02f - f * bh * 0.06f, -flen * 0.4f, 0.02f, flen, 0.075f,
                          fire ? ColorSlot.Glow : f == feathers - 1 ? ColorSlot.Dark : ColorSlot.Main, 90f + 6f + k * 14f, 0f, 0f, tip + "_feather" + f, fire, fire);
                    }
                    if (Has(VariantFeature.LightningMarks))
                        P(wing, PartShape.Box, side * 0.05f, 0.03f, -span * 0.25f, 0.03f, 0.01f, span * 0.4f, ColorSlot.Glow, 0f, side * 15f, 0f, wing + "_bolt", true, true);
                }

                // 2 chân + móng (gà có cựa)
                for (int side = -1; side <= 1; side += 2)
                {
                    string leg = side < 0 ? SpeciesBones.LegL : SpeciesBones.LegR;
                    Bone(leg, SpeciesBones.Body, side * bw * 0.2f, -bh * 0.36f, 0.02f);
                    Bone(SpeciesBones.Lower(leg), leg, 0f, -legUp, -0.01f);
                    Bone(SpeciesBones.Foot(leg), SpeciesBones.Lower(leg), 0f, -legLo, 0.02f);
                    P(leg, PartShape.Capsule, 0f, -legUp * 0.5f, 0f, bw * 0.22f * _legT, legUp + 0.04f, bw * 0.22f * _legT, ColorSlot.Main, name: leg + "_thigh");
                    P(SpeciesBones.Lower(leg), PartShape.Cylinder, 0f, -legLo * 0.5f, 0f, 0.035f * _legT, legLo, 0.035f * _legT, ColorSlot.Beak, name: leg + "_shin");
                    for (int t = -1; t <= 1; t++)   // 3 ngón trước
                        P(SpeciesBones.Foot(leg), PartShape.Cone, t * 0.025f, -0.005f, 0.01f, 0.025f, 0.08f, 0.02f, ColorSlot.Beak, 88f, t * 25f, 0f, leg + "_toe" + (t + 1));
                    P(SpeciesBones.Foot(leg), PartShape.Cone, 0f, 0.01f, -0.01f, 0.02f, 0.05f, 0.02f, ColorSlot.Claw, -80f, 0f, 0f, leg + "_hallux");
                    if (chicken && (Has(VariantFeature.MetalClaws) || _fierce > 0.3f))   // cựa
                        P(SpeciesBones.Lower(leg), PartShape.Cone, 0f, -legLo * 0.6f, -0.02f, 0.025f, 0.06f, 0.025f, ColorSlot.Claw, -110f, 0f, 0f, leg + "_spur");
                }

                // đuôi lông
                Bone(SpeciesBones.TailN(0), SpeciesBones.Body, 0f, bh * 0.12f, -bl * 0.44f);
                Bone(SpeciesBones.TailN(1), SpeciesBones.TailN(0), 0f, chicken ? 0.06f : 0.02f, -0.08f);
                Bone(SpeciesBones.SocketTailTip, SpeciesBones.TailN(1), 0f, 0.02f, -0.1f);
                if (chicken) RoosterTail();
                else FanTail(eagle);
                if (Has(VariantFeature.FireTail)) Flame(SpeciesBones.TailN(1), new Vector3(0f, 0.08f, -0.12f), 0.8f);
                if (Has(VariantFeature.ShadowWisps) || Has(VariantFeature.StarGlow) || Has(VariantFeature.MetalPlates))
                    BirdCoat(bw, bh, bl);
            }

            /// <summary>Đuôi gà: lông cong vồng lên rồi rủ xuống (2 khúc / lông); gà phượng: dài gấp đôi, rực màu và phát sáng.</summary>
            private void RoosterTail()
            {
                bool phoenix = Has(VariantFeature.Phoenix);
                int plumes = phoenix ? 7 : 5;
                string bone = SpeciesBones.TailN(1);
                for (int i = 0; i < plumes; i++)
                {
                    float k = i / (plumes - 1f) - 0.5f;   // -0.5..0.5
                    float len1 = (phoenix ? 0.26f : 0.17f) * (1f + _s.Slim * 0.2f) * (1f - 0.3f * _young), len2 = len1 * (phoenix ? 1.25f : 0.8f);
                    float el = 62f - Math.Abs(k) * 44f, yaw = k * 52f;
                    Vector3 d1 = BackDir(el, yaw), d2 = BackDir(el - 58f, yaw * 1.15f);
                    Vector3 lateral = Unit(Vector3.Cross(RotY(-Vector3.UnitZ, yaw), Vector3.UnitY));
                    Vector3 p1 = d1 * len1, p2 = p1 + d2 * len2;
                    float w = phoenix ? 0.09f : 0.07f;
                    ColorSlot c1 = phoenix ? (i % 2 == 0 ? ColorSlot.Comb : ColorSlot.Accent) : i % 2 == 0 ? ColorSlot.Main : ColorSlot.Dark, c2 = phoenix ? ColorSlot.Glow : ColorSlot.Dark;
                    P(bone, PartShape.Sphere, p1 * 0.5f, new Vector3(w, len1 * 1.2f, 0.014f), Orient(d1, lateral), c1, "tail_feather" + i, phoenix);
                    P(bone, PartShape.Sphere, (p1 + p2) * 0.5f, new Vector3(w * 0.9f, len2 * 1.2f, 0.012f), Orient(d2, lateral), c2, "tail_feather" + i + "_end", phoenix, phoenix);
                }
            }

            /// <summary>Đuôi chim sẻ / đại bàng: quạt lông phẳng xoè ra sau (đại bàng đuôi trắng).</summary>
            private void FanTail(bool eagle)
            {
                int plumes = eagle ? 5 : 4;
                string bone = SpeciesBones.TailN(1);
                for (int i = 0; i < plumes; i++)
                {
                    float k = i / (plumes - 1f) - 0.5f;
                    float len = (eagle ? 0.24f : 0.2f) * (1f + _s.Slim * 0.2f) * (1f - 0.25f * _young);
                    Vector3 d = BackDir(12f - Math.Abs(k) * 8f, k * 46f);
                    ColorSlot c = eagle ? ColorSlot.Second : Math.Abs(k) > 0.3f ? ColorSlot.Dark : ColorSlot.Main;
                    P(bone, PartShape.Sphere, d * (len * 0.5f), new Vector3(eagle ? 0.09f : 0.07f, len * 1.15f, 0.014f), Orient(d, Vector3.UnitY), c, "tail_feather" + i);
                }
            }

            /// <summary>Mỏ trên (gắn đầu) + mỏ dưới (gắn hàm) theo gene Mouth: ngắn / móc / dài / rộng.</summary>
            private void Beak(string head, string jaw, float hs, bool eagle)
            {
                int kind = eagle ? 1 : _d.Mouth;
                float len = hs * (kind == 2 ? 0.55f : kind == 3 ? 0.32f : 0.34f), w = hs * (kind == 3 ? 0.36f : 0.22f);
                P(head, PartShape.Cone, 0f, -hs * 0.02f, hs * 0.4f, w, len, w * 0.75f, ColorSlot.Beak, 90f, 0f, 0f, head + "_beak");
                if (kind == 1)   // mỏ móc
                    P(head, PartShape.Sphere, 0f, -hs * 0.07f, hs * 0.4f + len * 0.88f, w * 0.4f, w * 0.5f, w * 0.4f, ColorSlot.Beak, name: head + "_hook");
                P(jaw, PartShape.Cone, 0f, -hs * 0.02f, 0f, w * 0.7f, len * 0.7f, w * 0.4f, ColorSlot.Beak, 95f, 0f, 0f, jaw + "_beak_low");
            }

            /// <summary>Mào gà: gốc mào + 3..5 khía dọc đỉnh đầu (gene tai), giữa cao nhất; 2 yếm dưới mỏ. Gà chọi lửa: mào lửa.</summary>
            private void Comb(string head, float hs)
            {
                int n = _d.Ear == EarType.Folded ? 3 : _d.Ear == EarType.Fin ? 5 : 4;
                bool fire = Has(VariantFeature.FlameMane);
                ColorSlot col = fire ? ColorSlot.Glow : ColorSlot.Comb;
                P(head, PartShape.Sphere, 0f, hs * 0.42f, -hs * 0.02f, hs * 0.09f, hs * 0.12f, hs * 0.46f, col, name: head + "_comb_base", glow: fire);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f), k = t - 0.5f;
                    float h = hs * (0.2f + (0.5f - Math.Abs(k)) * 0.16f) * (fire ? 1.4f : 1f) * (1f - 0.2f * _young);
                    P(head, fire ? PartShape.Cone : PartShape.Sphere, 0f, hs * 0.44f + (fire ? 0f : h * 0.3f), hs * (0.16f - t * 0.38f), hs * 0.09f, h, hs * 0.14f, col,
                      -12f - 30f * t, 0f, 0f, head + "_comb" + i, fire, fire);
                }
                for (int side = -1; side <= 1; side += 2)
                    P(head, PartShape.Sphere, side * hs * 0.04f, -hs * 0.3f, hs * 0.4f, hs * 0.1f, hs * 0.22f, hs * 0.09f, ColorSlot.Comb, name: head + "_wattle" + (side < 0 ? "_l" : "_r"));
            }

            /// <summary>Mào lông chim theo gene tai: gai nhọn / chỏm tròn / không có / chùm lông dài.</summary>
            private void Crest(string head, float hs)
            {
                switch (_d.Ear)
                {
                    case EarType.Pointed:
                        for (int i = 0; i < 3; i++)
                            P(head, PartShape.Cone, 0f, hs * 0.38f, -hs * 0.1f * i, hs * 0.1f, hs * (0.3f - i * 0.06f), hs * 0.06f, ColorSlot.Dark, -35f - i * 15f, 0f, 0f, head + "_crest" + i);
                        break;
                    case EarType.Round:
                        P(head, PartShape.Sphere, 0f, hs * 0.44f, -hs * 0.05f, hs * 0.3f, hs * 0.22f, hs * 0.3f, ColorSlot.Second, name: head + "_tuft");
                        break;
                    case EarType.Fin:
                        P(head, PartShape.Capsule, 0f, hs * 0.5f, -hs * 0.3f, hs * 0.06f, hs * 0.6f, hs * 0.04f, ColorSlot.Accent, -60f, 0f, 0f, head + "_plume");
                        break;
                }
            }

            private void BirdCoat(float bw, float bh, float bl)
            {
                var bodyE = new Ell(SpeciesBones.Body, Vector3.Zero, new Vector3(bw, bh, bl));
                if (Has(VariantFeature.MetalPlates))
                {
                    P(SpeciesBones.Chest, PartShape.Sphere, 0f, 0f, bl * 0.22f, bw * 0.6f, bh * 0.5f, bl * 0.25f, ColorSlot.Horn, name: "breast_plate");
                    Decal(bodyE, new Vector3(0f, 1f, -0.2f), bw * 0.5f, bl * 0.4f, 0.02f, ColorSlot.Horn, "back_plate", Vector3.UnitZ);
                }
                if (Has(VariantFeature.StarGlow))
                    for (int i = 0; i < 4; i++)
                        Decal(bodyE, new Vector3((i % 2 - 0.5f) * 0.8f, 1f, (i - 1.5f) * 0.3f), 0.04f, 0.04f, 0.012f, ColorSlot.Glow, "star" + i, Vector3.UnitZ, true, true);
                if (Has(VariantFeature.ShadowWisps))
                    for (int i = 0; i < 3; i++)
                        P(SpeciesBones.SocketBack, PartShape.Sphere, (i - 1) * 0.1f, 0.06f + i * 0.04f, 0f, 0.07f, 0.07f, 0.07f, ColorSlot.Glow, name: "wisp" + i, glow: true, fx: true);
            }

            // ================================================================ rắn: đuôi uốn chữ S trên mặt đất, nửa thân trước ngẩng lên (1–2 đầu)

            public void Snake()
            {
                const int segs = 6;
                float r0 = 0.12f * _bodyW;
                float seg = 0.14f * (1f + _s.Slim * 0.15f) * (1f - 0.12f * _young);
                const float flat = 0.82f;   // thân hơi dẹt theo chiều đứng
                float Radius(int i) => r0 * (1f - 0.78f * (i / (float)segs) * (i / (float)segs));
                Bone(SpeciesBones.Root, null, 0f, 0f, 0f);
                Bone(SpeciesBones.Body, SpeciesBones.Root, 0f, r0 * flat, 0.06f);
                float lift = 0.15f * (1f - 0.15f * _young);
                Bone(SpeciesBones.Chest, SpeciesBones.Body, 0f, lift, 0.05f);
                Bone(SpeciesBones.SocketBack, SpeciesBones.Body, 0f, r0 * 0.9f, -seg * 0.6f);
                Bone(SpeciesBones.SocketBelly, SpeciesBones.Body, 0f, -r0 * 0.8f, 0f);
                Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, 0f, 0f, r0 * 0.9f);
                // đuôi chữ S: spine_1..6 lệch trái / phải theo hình sin, thon dần, sát đất
                float[] wave = { 0.7f, 1f, 0.55f, -0.15f, -0.7f, -0.9f };
                const float amp = 0.15f;
                string prev = SpeciesBones.Body;
                float px = 0f;
                for (int i = 1; i <= segs; i++)
                {
                    float x = wave[i - 1] * amp;
                    Bone(SpeciesBones.SpineN(i), prev, x - px, (Radius(i) - Radius(i - 1)) * flat, -seg);
                    px = x;
                    prev = SpeciesBones.SpineN(i);
                }
                Bone(SpeciesBones.SocketTailTip, prev, -0.03f, -Radius(segs) * 0.3f, -seg * 0.6f);
                bool ember = Has(VariantFeature.EmberMarks);
                for (int i = 0; i <= segs; i++)
                {
                    string bone = i == 0 ? SpeciesBones.Body : SpeciesBones.SpineN(i);
                    Vector3 to = i < segs ? B.Bone(SpeciesBones.SpineN(i + 1)).Pos : B.Bone(SpeciesBones.SocketTailTip).Pos;
                    float r = i < segs ? (Radius(i) + Radius(i + 1)) * 0.5f : Radius(segs) * 0.8f;
                    Link(bone, to, r * 2f, ColorSlot.Main, bone + "_seg", flat, face: Vector3.UnitY);
                    Vector3 mid = to * 0.5f;
                    Vector3 ringE = Orient(to, Vector3.UnitY);
                    bool band = _d.Pattern == FurPattern.Stripes || (_d.Pattern == FurPattern.Solid && i % 2 == 0) || ember;
                    if (band && i < segs)
                        P(bone, PartShape.Sphere, mid, new Vector3(r * 2.1f, to.Length() * 0.28f, r * 2f * flat * 1.06f), ringE, ember ? ColorSlot.Glow : ColorSlot.Pattern,
                          bone + "_band", ember, ember);
                    else if (_d.Pattern == FurPattern.Spots && i < segs)
                        P(bone, PartShape.Sphere, mid + new Vector3(0f, r * flat * 0.92f, 0f), new Vector3(r * 0.8f, r * 0.9f, r * 0.22f), ringE, ColorSlot.Pattern, bone + "_spot");
                    if (Has(VariantFeature.MetalPlates) && i % 2 == 1)
                        P(bone, PartShape.Sphere, mid + new Vector3(0f, r * flat * 0.9f, 0f), new Vector3(r * 1.3f, to.Length() * 0.55f, r * 0.5f), ringE, ColorSlot.Horn,
                          bone + "_plate");
                }
                if (Has(VariantFeature.WaterFins))
                    P(SpeciesBones.SpineN(segs), PartShape.Disc, -0.02f, 0.02f, -seg * 0.5f, 0.01f, 0.22f, 0.24f, ColorSlot.Membrane, 0f, 0f, 90f, "tail_fin");
                // nửa thân ngẩng: body -> chest (mặt trước là bụng sáng màu)
                Vector3 up1 = B.Bone(SpeciesBones.Chest).Pos;
                Link(SpeciesBones.Body, up1, r0 * 2f, ColorSlot.Main, "raise_seg");
                PartSpec belly = Link(SpeciesBones.Body, up1, r0 * 1.5f, ColorSlot.Second, "raise_belly");
                belly.Pos += new Vector3(0f, 0f, r0 * 0.36f);

                // đầu (1–2 đầu): cổ chẻ chữ Y từ ngực, đầu to tròn kiểu chibi
                float hs0 = 0.34f * _headK;
                for (int n = 1; n <= B.Heads; n++)
                {
                    string neck = SpeciesBones.NeckN(n), head = SpeciesBones.HeadN(n), jaw = SpeciesBones.JawN(n), sfx = n == 1 ? "" : "_" + n;
                    float side = B.Heads == 1 ? 0f : (n == 1 ? -1f : 1f);
                    float hs = hs0 * (B.Heads > 1 ? 0.88f : 1f);
                    Bone(neck, SpeciesBones.Chest, side * r0 * 0.9f, 0.1f * (1f - 0.1f * _young), 0.02f);
                    Vector3 ho = new Vector3(side * hs * 0.55f, 0.08f, 0.07f);
                    Bone(head, neck, ho.X, ho.Y, ho.Z);
                    int boneStart = B.Bones.Count, partStart = B.Parts.Count;
                    Bone(jaw, head, 0f, -hs * 0.22f, hs * 0.14f);
                    float nr = r0 * (B.Heads > 1 ? 0.85f : 0.95f);
                    Link(SpeciesBones.Chest, B.Bone(neck).Pos, nr * 2f, ColorSlot.Main, neck + "_base");
                    Link(neck, ho, nr * 1.8f, ColorSlot.Main, neck + "_seg");
                    PartSpec nb = Link(neck, ho, nr * 1.3f, ColorSlot.Second, neck + "_belly");
                    nb.Pos += new Vector3(0f, -nr * 0.15f, nr * 0.32f);
                    var skull = new Ell(head, new Vector3(0f, hs * 0.04f, hs * 0.08f), new Vector3(hs, hs * 0.72f, hs * 1.08f));
                    P(head, PartShape.Sphere, skull.C, skull.R * 2f, Vector3.Zero, ColorSlot.Main, head + "_skull");
                    P(jaw, PartShape.Sphere, 0f, 0f, hs * 0.06f, hs * 0.8f, hs * 0.24f, hs * 0.9f, ColorSlot.Second, name: jaw + "_chin");
                    Eyes(head, sfx, hs, skull, new Vector3(0.6f, 0.42f, 0.68f), 0.95f);
                    for (int s2 = -1; s2 <= 1; s2 += 2)   // 2 lỗ mũi
                    {
                        Vector3 np = SurfacePoint(skull, new Vector3(s2 * 0.16f, 0.3f, 0.94f), out Vector3 nn);
                        P(head, PartShape.Sphere, np, new Vector3(hs * 0.05f, hs * 0.03f, hs * 0.04f), Facing(nn, Vector3.UnitY), ColorSlot.Pupil, head + "_nostril" + (s2 < 0 ? "_l" : "_r"));
                    }
                    if (_d.Mouth >= 1 || _fierce > 0.4f)   // nanh
                    {
                        float fl = hs * (0.1f + 0.05f * _d.Mouth + 0.05f * _fierce) * (1f - 0.35f * _young);
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            P(head, PartShape.Cone, s2 * hs * 0.16f, -hs * 0.1f, hs * 0.62f, hs * 0.05f, fl, hs * 0.05f, ColorSlot.White, 180f, 0f, 0f, head + "_fang" + (s2 < 0 ? "_l" : "_r"));
                    }
                    if (_d.Mouth >= 2)   // lưỡi chẻ thè ra
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            P(jaw, PartShape.Capsule, s2 * hs * 0.03f, hs * 0.02f, hs * 0.66f, hs * 0.03f, hs * (_d.Mouth == 3 ? 0.36f : 0.24f), hs * 0.015f, ColorSlot.Tongue,
                              90f, s2 * 12f, 0f, jaw + "_tongue" + (s2 < 0 ? "_l" : "_r"));
                    if (Has(VariantFeature.CobraHood) || _d.Ear == EarType.Pointed)   // mang bành (hổ mang / gene tai nhọn)
                    {
                        ColorSlot hood = Has(VariantFeature.CobraHood) && ember ? ColorSlot.Glow : ColorSlot.Second;
                        for (int s2 = -1; s2 <= 1; s2 += 2)
                            P(neck, PartShape.Sphere, new Vector3(s2 * hs * 0.34f, ho.Y * 0.45f, -0.01f), new Vector3(hs * 0.7f, hs * 1.05f, 0.025f),
                              Orient(new Vector3(s2 * 0.3f, 1f, 0f), Vector3.UnitZ), hood, neck + "_hood" + (s2 < 0 ? "_l" : "_r"), hood == ColorSlot.Glow);
                    }
                    if (n == 1)
                    {
                        Bone(SpeciesBones.SocketMouth, head, 0f, -hs * 0.1f, hs * 0.65f);
                        Bone(SpeciesBones.SocketHeadTop, head, 0f, skull.C.Y + skull.R.Y, skull.C.Z);
                        _hs = hs;
                        _skull = skull;
                    }
                    if (side != 0f) YawGroup(head, boneStart, partStart, side * 20f);
                }
                if (Has(VariantFeature.ShadowWisps) || Has(VariantFeature.StarGlow))
                    for (int i = 0; i < 3; i++)
                        P(SpeciesBones.SocketBack, PartShape.Sphere, (i - 1) * 0.1f, 0.06f + i * 0.03f, 0f, 0.06f, 0.06f, 0.06f, ColorSlot.Glow, name: "wisp" + i, glow: true, fx: true);
            }
        }
    }
}
