using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bộ lông DNA + phong cách ngầu / dễ thương trên model 3D (24/12/2026): hết thú trắng trơn, gene nào cũng hiện, 2 bé khác DNA thì khác hình,
    /// nắn lưới không hở / không NaN, ảnh vùng lông có đủ cho 12 model, tên số khớp với shader.
    /// </summary>
    public class CoatLookTests
    {
        private static readonly PetStyle Mid = new PetStyle(0.3f, 0.2f);

        private static PetDna Tabby() => new PetDna { Species = (int)Species.Cat, Variant = 0, FurHue = 4, FurSat = 5, FurVal = 5, Pattern = FurPattern.Stripes, BellyTone = 1 };

        private static float Gap(PetColor a, PetColor b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

        private static string Shot(PetDna d, PetStyle s, EvolutionStage stage = EvolutionStage.Teen, AdultForm form = AdultForm.None)
        {
            var sb = new StringBuilder();
            foreach (CoatProps.Item i in CoatProps.For(CoatLook.For(d, stage, form, s), Anchors(), Rest()).Items) sb.Append(i.Name).Append(i.Value.ToString("0.000")).Append(' ');
            MorphLook m = MorphLook.For(d, stage, form, s);
            foreach (var f in typeof(MorphLook).GetFields()) sb.Append(f.Name).Append(((float)f.GetValue(m)).ToString("0.000")).Append(' ');
            return sb.ToString();
        }

        private static CoatProps.RestFrame Rest() => new CoatProps.RestFrame { Half = 0.5f, Height = 1f };

        private static MorphAnchors Anchors()
        {
            var a = new MorphAnchors
            {
                Eyes = new[]
                {
                    new MorphAnchors.Eye { Center = new Vector3(-0.07f, 0.62f, 0.4f), Normal = Vector3.Normalize(new Vector3(-0.3f, 0f, 1f)), Up = Vector3.UnitY, A = 0.04f, B = 0.032f },
                    new MorphAnchors.Eye { Center = new Vector3(0.07f, 0.62f, 0.4f), Normal = Vector3.Normalize(new Vector3(0.3f, 0f, 1f)), Up = Vector3.UnitY, A = 0.04f, B = 0.032f },
                },
                Neck = new Vector3(0f, 0.5f, 0.15f), Chest = new Vector3(0f, 0.35f, 0.1f),
                Ear0 = new Vector3(-0.08f, 0.72f, 0.28f), Ear0Tip = new Vector3(-0.12f, 0.86f, 0.28f),
                Ear1 = new Vector3(0.08f, 0.72f, 0.28f), Ear1Tip = new Vector3(0.12f, 0.86f, 0.28f),
                Tail = new[] { new Vector3(0f, 0.45f, -0.3f), new Vector3(0f, 0.55f, -0.38f), new Vector3(0f, 0.7f, -0.42f), new Vector3(0f, 0.85f, -0.42f) },
            };
            a.FindNose(Ball(out _));
            return a;
        }

        /// <summary>Đầu giả: quả cầu bán kính 0,17 quanh (0, 0.6, 0.28).</summary>
        private static Vector3[] Ball(out Vector3[] nrm)
        {
            var p = new List<Vector3>();
            var n = new List<Vector3>();
            for (int i = 0; i <= 24; i++)
                for (int j = 0; j <= 48; j++)
                {
                    double t = Math.PI * i / 24, f = 2 * Math.PI * j / 48;
                    var d = new Vector3((float)(Math.Sin(t) * Math.Cos(f)), (float)Math.Cos(t), (float)(Math.Sin(t) * Math.Sin(f)));
                    n.Add(d);
                    p.Add(new Vector3(0f, 0.6f, 0.28f) + d * 0.17f);
                }
            nrm = n.ToArray();
            return p.ToArray();
        }

        // ------------------------------------------------------------------ hết thú trắng

        [Test]
        public void Palette_NeverNearWhite_AllGenesCount()
        {
            var seen = new HashSet<string>();
            for (int h = 0; h < 64; h++)
                for (int s = 0; s < 8; s++)
                    for (int v = 0; v < 8; v++)
                    {
                        PetColor c = FurPalette.Of(h, s, v);
                        Assert.Less(FurPalette.Luma(c), 0.86f, $"lông {h}/{s}/{v} gần trắng");
                        Assert.Greater(FurPalette.Luma(c), 0.08f, $"lông {h}/{s}/{v} đen kịt");
                        if (h % 4 == 0 && s % 3 == 0 && v % 3 == 0) seen.Add(c.R.ToString("0.00") + c.G.ToString("0.00") + c.B.ToString("0.00"));
                    }
            Assert.Greater(seen.Count, 130, "gene màu lông phải ra nhiều màu (trước chỉ có 6)");
        }

        [Test]
        public void RandomCats_NoneIsPlainWhite()
        {
            var rng = new SeededRandom(2412);
            for (int i = 0; i < 600; i++)
            {
                PetDna d = DnaGenerator.Random(rng, 1, Species.Cat);
                CoatLook l = CoatLook.For(d, EvolutionStage.Teen, AdultForm.None, Mid);
                if (FurPalette.Luma(l.Fur) < 0.78f) continue;
                // nền sáng (Tam Thể, Xiêm, Tuyết): phải có chóp / mảng khác màu nhìn thấy được
                float contrast = 0f;
                if (l.PatchAmtA > 0.4f) contrast = Math.Max(contrast, Gap(l.Fur, l.PatchA));
                if (l.Ears > 0.5f && l.Tail > 0.5f) contrast = Math.Max(contrast, Gap(l.Fur, l.Point));
                Assert.Greater(contrast, 0.3f, "bé trắng trơn: " + d);
            }
        }

        [Test]
        public void RandomCats_AllLookDifferent()
        {
            var rng = new SeededRandom(7);
            var seen = new HashSet<string>();
            for (int i = 0; i < 300; i++) seen.Add(Shot(DnaGenerator.Random(rng, 1, Species.Cat), Mid));
            Assert.Greater(seen.Count, 298);
        }

        [Test]
        public void EveryLookGene_ChangesTheModel()
        {
            string before = Shot(Tabby(), Mid);
            void Check(string gene, Action<PetDna> set)
            {
                PetDna d = Tabby();
                set(d);
                Assert.AreNotEqual(before, Shot(d, Mid), "gene " + gene + " không hiện trên model");
            }
            Check("FurHue", d => d.FurHue = 40);
            Check("FurSat", d => d.FurSat = 1);
            Check("FurVal", d => d.FurVal = 2);
            Check("BellyTone", d => d.BellyTone = 3);
            Check("Pattern", d => d.Pattern = FurPattern.Spots);
            Check("PatternHue", d => d.PatternHue = 6);
            Check("PawsDark", d => d.PawsDark = 3);
            Check("EarTipDark", d => d.EarTipDark = 3);
            Check("Face", d => d.Face = 1);
            Check("Face", d => d.Face = 2);
            Check("EyeColor", d => d.EyeColor = 5);
            Check("EyeShape", d => d.EyeShape = EyeShape.Sleepy);
            Check("Mouth", d => d.Mouth = 3);
            Check("Accent", d => d.Accent = 3);
            Check("Ear", d => d.Ear = EarType.Folded);
            Check("Tail", d => d.Tail = TailType.Puff);
            Check("HeadSize", d => d.HeadSize = 14);
            Check("LegLength", d => d.LegLength = 14);
            Check("Chubby", d => d.Chubby = 14);
            for (int v = 1; v <= 5; v++)
            {
                int k = v;
                Check("Variant " + k, d => d.Variant = k);
            }
        }

        [Test]
        public void ElementForm_KeepsDnaReadable()
        {
            PetDna orange = Tabby(), blue = Tabby();
            blue.FurHue = 39;
            foreach (AdultForm f in ModelCatalog.Forms)
                foreach (EvolutionStage s in new[] { EvolutionStage.Adult, EvolutionStage.Ultimate })
                    Assert.Greater(Gap(CoatLook.For(orange, s, f, Mid).Fur, CoatLook.For(blue, s, f, Mid).Fur), 0.35f, s + " " + f + ": 2 bé khác màu DNA vẫn phải khác nhau");
        }

        // ------------------------------------------------------------------ ngầu / dễ thương

        [Test]
        public void Style_FollowsRaising()
        {
            PetGrowth Pet(EvolutionStage s, float care, float fight)
            {
                var g = new PetGrowth { Stage = s };
                g.Training.Care = care;
                g.Training.Strength = fight * 0.5f;
                g.Training.Speed = fight * 0.5f;
                g.CareHours.AddRange(new[] { 90f, 90f, 90f });
                return g;
            }
            PetStyle none = PetStyleRules.Of(Pet(EvolutionStage.Adult, 0f, 0f)), care = PetStyleRules.Of(Pet(EvolutionStage.Adult, 200f, 0f));
            PetStyle fight = PetStyleRules.Of(Pet(EvolutionStage.Adult, 0f, 200f)), both = PetStyleRules.Of(Pet(EvolutionStage.Adult, 200f, 200f));
            Assert.Greater(care.Cute, 0.8f);
            Assert.Less(care.Cool, 0.05f);
            Assert.Greater(fight.Cool, 0.85f);
            Assert.Less(fight.Cute, 0.2f);
            Assert.Greater(Math.Min(both.Cute, both.Cool), 0.8f, "có thể có cả 2");
            Assert.Less(Math.Max(none.Cute, none.Cool), 0.2f);
            Assert.AreEqual("Vừa ngầu vừa dễ thương", PetStyleRules.NameOf(both));
            Assert.AreEqual("Ngầu", PetStyleRules.NameOf(fight));
            Assert.AreEqual("Dễ thương", PetStyleRules.NameOf(care));

            // bé con luôn dễ thương sẵn, chưa ngầu hẳn được
            PetStyle baby = PetStyleRules.Of(Pet(EvolutionStage.Baby, 0f, 500f));
            Assert.GreaterOrEqual(baby.Cute, 0.6f);
            Assert.LessOrEqual(baby.Cool, 0.36f);
        }

        [Test]
        public void Style_GrowthLookCarriesIt()
        {
            var cfg = new EvolutionConfig();
            var pet = new PetData();
            pet.Growth.Stage = EvolutionStage.Teen;
            pet.Growth.Training.Strength = 300f;
            Assert.Greater(EvolutionRules.Look(pet, DateTime.UtcNow, cfg).Style.Cool, 0.7f);
            Assert.Greater(EvolutionRules.LookOf(EvolutionStage.Adult, AdultForm.Fire, cfg).Style.Cool, 0.4f);
        }

        [Test]
        public void Style_ChangesFace()
        {
            CoatLook cute = CoatLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, new PetStyle(1f, 0f)), cool = CoatLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, new PetStyle(0f, 1f));
            CoatLook both = CoatLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, new PetStyle(1f, 1f));
            Assert.Greater(cute.Pupil, cool.Pupil * 1.8f);
            Assert.Greater(cute.BlushAmt, 0.5f);
            Assert.AreEqual(0f, cool.BlushAmt, 1e-4f);
            Assert.Greater(cool.PaintAmt, 0.8f);
            Assert.AreEqual(0f, cute.PaintAmt, 1e-4f);
            Assert.Greater(cool.EyeBrow, cute.EyeBrow + 0.3f);
            Assert.Greater(both.PaintAmt, 0.8f);
            Assert.Greater(both.BlushAmt, 0.2f);
            MorphLook mc = MorphLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, new PetStyle(1f, 0f)), mk = MorphLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, new PetStyle(0f, 1f));
            Assert.Greater(mc.Eye, mk.Eye);
            Assert.Greater(mc.Cheek, mk.Cheek);
            Assert.Greater(mk.Leg, mc.Leg);
            Assert.Greater(mk.Ruff, mc.Ruff);
        }

        [Test]
        public void StyledModelFiles_TriedFirst_OnlyWhenLeaning()
        {
            Assert.AreEqual("Cat_Teen", ModelCatalog.Candidates(Species.Cat, EvolutionStage.Teen, AdultForm.None, Mid)[0]);
            Assert.AreEqual(new[] { "Cat_Teen_Cute", "Cat_Teen" }, ModelCatalog.Candidates(Species.Cat, EvolutionStage.Teen, AdultForm.None, new PetStyle(0.9f, 0f)).GetRange(0, 2).ToArray());
            Assert.AreEqual(new[] { "Cat_Adult_Fire_Cool", "Cat_Adult_Fire_Cute", "Cat_Adult_Fire" },
                            ModelCatalog.Candidates(Species.Cat, EvolutionStage.Adult, AdultForm.Fire, new PetStyle(0.7f, 0.9f)).GetRange(0, 3).ToArray());
            Assert.AreEqual("Cat_Adult_Fire_Cute", ModelCatalog.Candidates(Species.Cat, EvolutionStage.Adult, AdultForm.Fire, new PetStyle(0.9f, 0.7f))[0]);
            Assert.AreEqual(AdultForm.Fire, ModelCatalog.FormOf("Cat_Adult_Fire_Cool"));
            Assert.AreEqual(AdultForm.None, ModelCatalog.FormOf("Cat_Teen_Cute"));
            Assert.AreEqual(EvolutionStage.Teen, ModelCatalog.StageOf("Cat_Teen_Cute", EvolutionStage.Baby));
            Assert.IsTrue(ModelCatalog.IsStyled("Cat_Teen_Cute"));
            Assert.IsFalse(ModelCatalog.IsStyled("Cat_Teen"));
        }

        // ------------------------------------------------------------------ nắn lưới

        [Test]
        public void Morph_Neutral_KeepsShape()
        {
            Vector3[] p = Ball(out Vector3[] n), q = (Vector3[])p.Clone();
            var z = new ModelMorph.Zone[p.Length];
            for (int i = 0; i < z.Length; i++) z[i].Head = 1f;
            ModelMorph.Apply(q, n, z, Anchors(), new MorphLook());
            for (int i = 0; i < p.Length; i++) Assert.Less(Vector3.Distance(p[i], q[i]), 1e-5f);
        }

        [Test]
        public void Morph_AllLooks_FiniteSmallAndSeamless()
        {
            Vector3[] src = Ball(out Vector3[] sn);
            var rng = new SeededRandom(99);
            for (int k = 0; k < 40; k++)
            {
                PetDna d = DnaGenerator.Random(rng, 1, Species.Cat);
                var look = MorphLook.For(d, EvolutionStage.Teen, AdultForm.None, new PetStyle(k % 3 / 2f, k % 5 / 4f));
                foreach (int zone in new[] { 0, 1, 2 })   // mặt, tai, đuôi
                {
                    var p = (Vector3[])src.Clone();
                    var n = (Vector3[])sn.Clone();
                    var z = new ModelMorph.Zone[p.Length];
                    for (int i = 0; i < z.Length; i++) z[i] = zone == 0 ? new ModelMorph.Zone { Head = 1f } : zone == 1 ? new ModelMorph.Zone { Head = 1f, Ear0 = 1f } : new ModelMorph.Zone { Tail = 1f };
                    ModelMorph.Apply(p, n, z, Anchors(), look);
                    for (int i = 0; i < p.Length; i++)
                    {
                        Assert.IsFalse(float.IsNaN(p[i].X + p[i].Y + p[i].Z + n[i].X + n[i].Y + n[i].Z), "NaN");
                        Assert.AreEqual(1f, n[i].Length(), 1e-3f);
                        if (zone == 0) Assert.Less(Vector3.Distance(p[i], src[i]), 0.06f, "mặt méo quá: " + d);
                    }
                    for (int i = 0; i <= 24; i++)   // cột đầu và cột cuối của cầu trùng chỗ = đường nối UV
                        Assert.Less(Vector3.Distance(p[i * 49], p[i * 49 + 48]), 2e-4f, "hở lưới ở đường nối UV");
                }
            }
        }

        /// <summary>Ống đuôi cong gắt + đuôi xù nhất: không tam giác nào bị gập ngược (gập ngược = lỗ thủng trên đuôi).</summary>
        [Test]
        public void Morph_CurvedTail_NeverFolds()
        {
            MorphAnchors a = Anchors();
            a.Tail = new[]
            {
                new Vector3(0f, 0.42f, -0.28f), new Vector3(0f, 0.43f, -0.35f), new Vector3(0f, 0.49f, -0.4f), new Vector3(0f, 0.57f, -0.42f),
                new Vector3(0f, 0.65f, -0.41f), new Vector3(0f, 0.72f, -0.37f), new Vector3(0f, 0.77f, -0.31f),
            };
            const int Rings = 60, Sides = 24;
            var p = new List<Vector3>();
            for (int i = 0; i <= Rings; i++)
            {
                float t = i / (float)Rings * (a.Tail.Length - 1);
                int k = Math.Min((int)t, a.Tail.Length - 2);
                Vector3 c = Vector3.Lerp(a.Tail[k], a.Tail[k + 1], t - k), dir = Vector3.Normalize(a.Tail[Math.Min(k + 2, a.Tail.Length - 1)] - a.Tail[Math.Max(k - 1, 0)]);
                Vector3 side = Vector3.UnitX, up = Vector3.Cross(dir, side);
                for (int j = 0; j < Sides; j++)
                {
                    double f = 2 * Math.PI * j / Sides;
                    p.Add(c + (side * (float)Math.Cos(f) + up * (float)Math.Sin(f)) * 0.045f);
                }
            }
            foreach (TailType tail in new[] { TailType.Fox, TailType.Tuft, TailType.Puff, TailType.Fin, TailType.Curl })
            {
                PetDna d = Tabby();
                d.Tail = tail;
                Vector3[] q = p.ToArray();
                var z = new ModelMorph.Zone[q.Length];
                for (int i = 0; i < z.Length; i++) z[i].Tail = 1f;
                ModelMorph.Apply(q, null, z, a, MorphLook.For(d, EvolutionStage.Teen, AdultForm.None, Mid));
                int folded = 0;
                for (int i = 0; i < Rings; i++)
                    for (int j = 0; j < Sides; j++)
                    {
                        int v0 = i * Sides + j, v1 = i * Sides + (j + 1) % Sides, v2 = v0 + Sides;
                        Vector3 before = Vector3.Cross(p[v1] - p[v0], p[v2] - p[v0]), after = Vector3.Cross(q[v1] - q[v0], q[v2] - q[v0]);
                        if (Vector3.Dot(before, after) < 0f) folded++;
                    }
                Assert.AreEqual(0, folded, tail + ": đuôi bị gập lưới");
            }
        }

        /// <summary>
        /// Tai cụp (26/12: mép tai răng cưa, lưng tai rách): tai mèo rỗng lòng, trọng số xương không đều, cụp ở mọi tuổi. Gập xong không mặt nào lộn ngược,
        /// chóp tai chúc ra trước và thấp hơn chỗ gập, đường nối UV không hở, pháp tuyến theo đúng mặt lưới.
        /// </summary>
        [Test]
        public void Morph_FoldedEar_IsSmooth()
        {
            MorphAnchors a = Anchors();
            Vector3 ax = Vector3.Normalize(a.Ear0Tip - a.Ear0), fwd = Vector3.UnitZ, front = Vector3.Normalize(fwd - ax * Vector3.Dot(fwd, ax)), across = Vector3.Cross(ax, front);
            float len = Vector3.Distance(a.Ear0, a.Ear0Tip);
            const int Rings = 16, Sides = 20;   // thưa như lưới tai thật; cột cuối trùng cột đầu = đường nối UV
            var p = new List<Vector3>();
            var z = new List<ModelMorph.Zone>();
            for (int i = 0; i <= Rings; i++)
                for (int j = 0; j <= Sides; j++)
                {
                    float t = i / (float)Rings, r = 1.02f - t;
                    double f = 2 * Math.PI * (j % Sides) / Sides;
                    float x = (float)Math.Cos(f) * 0.6f * r, y = (float)Math.Sin(f) * (0.45f * r);
                    if (y > 0f) y *= 0.35f;   // lòng tai lõm vào
                    p.Add(a.Ear0 + (ax * t + across * x + front * y) * len);
                    z.Add(new ModelMorph.Zone { Head = 1f, Ear0 = Math.Min(1f, 0.25f + t * 1.1f + 0.12f * (float)Math.Sin(f * 2 + i)) });
                }
            var tris = new List<int>();
            for (int i = 0; i < Rings; i++)
                for (int j = 0; j < Sides; j++)
                {
                    int v0 = i * (Sides + 1) + j, v1 = v0 + 1, v2 = v0 + Sides + 1;
                    tris.AddRange(new[] { v0, v1, v2, v1, v2 + 1, v2 });
                }
            Vector3 Face(IReadOnlyList<Vector3> v, int t) => Vector3.Cross(v[tris[t + 1]] - v[tris[t]], v[tris[t + 2]] - v[tris[t]]);
            var n0 = new Vector3[p.Count];
            for (int t = 0; t < tris.Count; t += 3)
                for (int c = 0; c < 3; c++) n0[tris[t + c]] += Face(p, t);
            for (int i = 0; i < n0.Length; i++) n0[i] = Vector3.Normalize(n0[i]);
            a.FindEars(p, z);
            Assert.Greater(Vector3.Dot(Vector3.Normalize(a.Ear0Front), front), 0.95f, "đo ra hướng lòng tai");
            PetDna d = Tabby();
            d.Ear = EarType.Folded;
            foreach (EvolutionStage stage in new[] { EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult })
            {
                MorphLook look = MorphLook.For(d, stage, stage == EvolutionStage.Adult ? AdultForm.Shadow : AdultForm.None, Mid);
                Vector3[] q = p.ToArray(), n = (Vector3[])n0.Clone();
                ModelMorph.Apply(q, n, z, a, look);
                ModelMorph.SmoothFold(p, q, n, tris, z, a, look);
                int bad = 0;
                for (int t = 0; t < tris.Count; t += 3)
                {
                    Vector3 f = Face(q, t);
                    if (f.LengthSquared() > 1e-14f && Vector3.Dot(f, n[tris[t]] + n[tris[t + 1]] + n[tris[t + 2]]) < 0f) bad++;
                }
                Assert.AreEqual(0, bad, stage + ": mặt tai lộn ngược");
                for (int i = 0; i <= Rings; i++) Assert.Less(Vector3.Distance(q[i * (Sides + 1)], q[i * (Sides + 1) + Sides]), 1e-5f, "hở ở đường nối UV");
                Vector3 tip = q[Rings * (Sides + 1)], bend = Vector3.Zero;
                for (int j = 0; j < Sides; j++) bend += q[Rings / 2 * (Sides + 1) + j] / Sides;
                Assert.Greater(Vector3.Dot(tip - a.Ear0, front), 0.2f * len, stage + ": chóp tai gập ra trước");
                Assert.Less(Vector3.Dot(tip - bend, ax), 0.12f * len, stage + ": chóp tai không còn dựng");
            }
        }

        /// <summary>Hệ có sừng / vây / giáp gắn chung xương tai: gập tai là gập luôn sừng nên các hệ này giữ tai đứng.</summary>
        [Test]
        public void Morph_HornedForms_KeepEarsUp()
        {
            PetDna d = Tabby();
            d.Ear = EarType.Folded;
            foreach (AdultForm f in new[] { AdultForm.Fire, AdultForm.Water, AdultForm.Steel }) Assert.AreEqual(0f, MorphLook.For(d, EvolutionStage.Adult, f, Mid).EarFold, f.ToString());
            foreach (AdultForm f in new[] { AdultForm.Light, AdultForm.Shadow }) Assert.AreEqual(1f, MorphLook.For(d, EvolutionStage.Adult, f, Mid).EarFold, f.ToString());
        }

        [Test]
        public void Nose_FoundOnFrontOfFace()
        {
            MorphAnchors a = Anchors();
            Assert.AreEqual(0f, a.Nose.X, 0.03f);
            Assert.Less(a.Nose.Y, 0.62f);
            Assert.Greater(a.Nose.Z, 0.4f);
            Assert.Less(a.Mouth.Y, a.Nose.Y);
        }

        [Test]
        public void Winding_RepairsFlippedPatches_LeavesGoodMeshAlone()
        {
            Vector3[] p = Ball(out Vector3[] n);
            var tris = new List<int>();
            for (int i = 0; i < 24; i++)
                for (int j = 0; j < 48; j++)
                {
                    int a = i * 49 + j, b = a + 1, c = a + 49, d = c + 1;
                    if (i > 0) tris.AddRange(new[] { a, b, d });
                    if (i < 23) tris.AddRange(new[] { a, d, c });
                }
            int[] good = tris.ToArray();
            if (Outward(p, good) < 0.5f)
                for (int i = 0; i < good.Length; i += 3) (good[i + 1], good[i + 2]) = (good[i + 2], good[i + 1]);
            Assert.AreEqual(1f, Outward(p, good), 1e-5f);
            int[] same = (int[])good.Clone();
            Assert.AreEqual(0, MeshWinding.Repair(p, same));
            CollectionAssert.AreEqual(good, same);

            var bad = (int[])good.Clone();
            int flipped = 0;
            for (int i = 0; i < bad.Length; i += 3)
                if (p[bad[i]].Y > 0.55f || p[bad[i]].X > 0.05f)   // phần lớn quay vào trong, còn 1 mảng đúng
                {
                    (bad[i + 1], bad[i + 2]) = (bad[i + 2], bad[i + 1]);
                    flipped++;
                }
            Assert.AreEqual(flipped, MeshWinding.Repair(p, bad));
            Assert.AreEqual(1f, Outward(p, bad), 1e-5f);

            var nn = new Vector3[n.Length];
            for (int i = 0; i < nn.Length; i++) nn[i] = i % 2 == 0 ? -n[i] : n[i];
            MeshWinding.FixNormals(p, bad, nn);
            for (int i = 0; i < nn.Length; i++) Assert.Greater(Vector3.Dot(nn[i], n[i]), 0.9f);
        }

        /// <summary>Phần tam giác có mặt trước quay ra ngoài quả cầu.</summary>
        private static float Outward(Vector3[] p, int[] t)
        {
            int ok = 0;
            for (int i = 0; i < t.Length; i += 3)
                if (Vector3.Dot(Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]), p[t[i]] - new Vector3(0f, 0.6f, 0.28f)) > 0f) ok++;
            return ok * 3f / t.Length;
        }

        // ------------------------------------------------------------------ file kèm theo

        private static string Resources()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string p = Path.Combine(dir.FullName, "Assets", "PawAI", "Resources");
                    if (Directory.Exists(p)) return p;
                }
            return null;
        }

        [Test]
        public void CoatMaps_ShippedForAllCatModels()
        {
            string res = Resources();
            Assert.IsNotNull(res);
            foreach (string m in ModelCatalog.FullSet(Species.Cat))
                foreach (string kind in new[] { "_Coat", "_Mark" })
                {
                    string path = Path.Combine(res, "ModelTextures", m + kind + ".png");
                    Assert.IsTrue(File.Exists(path), "thiếu " + m + kind + ": chạy Tools/Blender/coat_masks.py");
                    byte[] b = File.ReadAllBytes(path);
                    int w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                    Assert.AreEqual(1024, w, m + kind);
                    Assert.AreEqual(1024, h, m + kind);
                    Assert.AreEqual(6, b[25], m + kind + " phải có 4 kênh RGBA");
                }
        }

        [Test]
        public void ShaderHasEveryProperty()
        {
            // da và các lớp lông dùng chung khối hằng số trong PawAIModelCoat.hlsl
            string dir = Path.Combine(Resources(), "Shaders"), skin = File.ReadAllText(Path.Combine(dir, "ModelSkin.shader")), fur = File.ReadAllText(Path.Combine(dir, "ModelFur.shader"));
            string coat = File.ReadAllText(Path.Combine(dir, "PawAIModelCoat.hlsl"));
            string cbuffer = coat.Substring(coat.IndexOf("CBUFFER_START", StringComparison.Ordinal), coat.IndexOf("CBUFFER_END", StringComparison.Ordinal) - coat.IndexOf("CBUFFER_START", StringComparison.Ordinal));
            StringAssert.Contains("PawAIModelCoat.hlsl", skin);
            StringAssert.Contains("PawAIModelCoat.hlsl", fur);
            foreach (CoatProps.Item i in CoatProps.For(CoatLook.For(Tabby(), EvolutionStage.Teen, AdultForm.None, Mid), Anchors(), Rest()).Items)
            {
                StringAssert.Contains(i.Name + " (\"", skin, i.Name + " thiếu trong Properties của ModelSkin (SRP Batcher cần đủ)");
                StringAssert.Contains(i.Name + " (\"", fur, i.Name + " thiếu trong Properties của ModelFur");
                StringAssert.Contains(i.Name, cbuffer, i.Name + " thiếu trong CBUFFER");
            }
        }

        [Test]
        public void EyesStayCatSizedOnEveryModel()
        {
            // model gen có mắt to nhỏ lệch nhau (nửa bề ngang 0,25 – 0,37 khoảng cách 2 mắt): mắt vẽ kéo hết về cỡ mèo thật
            float Width(float a) => CoatProps.WidthOf(new MorphAnchors.Eye { A = a, B = a * 0.6f }, 0.16f) / 0.16f;
            Assert.Less(Width(0.373f * 0.16f) / Width(0.253f * 0.16f), 1.05f);
            Assert.That(Width(0.29f * 0.16f), Is.InRange(0.2f, 0.25f));
            Assert.That(CoatProps.AspectOf(new MorphAnchors.Eye { A = 1f, B = 0.41f }), Is.GreaterThan(0.65f));
            for (int shape = 0; shape < 6; shape++)
                foreach (float cute in new[] { 0f, 1f })
                {
                    PetDna d = Tabby();
                    d.EyeShape = (EyeShape)shape;
                    CoatLook l = CoatLook.For(d, EvolutionStage.Teen, AdultForm.None, new PetStyle(cute, 1f - cute));
                    Assert.That(l.EyeSize, Is.InRange(0.95f, 1.12f), "dễ thương nhất mắt cũng không phình thành hình dán");
                    Assert.That(l.Pupil, Is.InRange(0.1f, 0.78f));
                    Assert.Less(l.Liner, 0.14f, "mí là viền da mảnh");
                }
        }
    }
}
