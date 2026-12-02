using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>
    /// Phase 20: thân da liền bọc xương của 5 loài đã làm đẹp — lưới hợp lệ (đỉnh hữu hạn, pháp tuyến đơn vị, tam giác đúng chỉ số), trọng số
    /// bám xương đúng (tổng = 1, đỉnh ở chóp đuôi bám xương đuôi, đỉnh ở đầu bám xương đầu), đủ xương chuẩn để mọi chuyển động chạy, mắt đúng số đầu,
    /// bản vẽ trung gian có đủ bộ phận để giáp bám đúng mặt da, dựng lại ra y hệt; 7 loài còn lại chưa có thân da liền.
    /// </summary>
    public class SculptTests
    {
        private static IEnumerable<(Species s, int variant, EvolutionStage stage, AdultForm form)> Cases()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                yield return (s, 0, EvolutionStage.Baby, AdultForm.None);
                yield return (s, 0, EvolutionStage.Teen, AdultForm.Fire);
                foreach (AdultForm f in SpeciesForms.Elements) yield return (s, 0, EvolutionStage.Adult, f);
                yield return (s, 5, EvolutionStage.Ultimate, AdultForm.Shadow);   // dòng máu đặc biệt (2 đầu, đuôi dài, răng kiếm...)
            }
        }

        private static SculptSpec Spec(Species s, int variant, EvolutionStage stage, AdultForm form, ulong seed = 11) =>
            SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(seed), 1, s, variant), stage, form);

        private static bool Finite(Vector3 v) => !(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) || float.IsInfinity(v.X) || float.IsInfinity(v.Y) || float.IsInfinity(v.Z));

        [Test]
        public void Showcase_BuildsValidSkinnedMeshes()
        {
            foreach (var c in Cases())
            {
                string label = c.s + "/" + c.variant + "/" + c.stage + "/" + c.form;
                SculptSpec spec = Spec(c.s, c.variant, c.stage, c.form);
                Assert.IsNotNull(spec, label);
                SculptMesh m = Sculptor.Build(spec);
                Assert.That(m.VertexCount, Is.InRange(1500, 30000), label + ": số đỉnh hợp lý cho điện thoại");
                Assert.That(m.TriangleCount, Is.InRange(2000, 40000), label);
                foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.VertexCount - 1), label);
                for (int i = 0; i < m.VertexCount; i++)
                {
                    Assert.IsTrue(Finite(m.Positions[i]), label + ": đỉnh hỏng");
                    Assert.That(m.Normals[i].Length(), Is.InRange(0.98f, 1.02f), label + ": pháp tuyến");
                    float sum = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        Assert.That(m.BoneIndex[i * 4 + k], Is.InRange(0, spec.Bones.Count - 1), label);
                        Assert.GreaterOrEqual(m.BoneWeight[i * 4 + k], 0f);
                        sum += m.BoneWeight[i * 4 + k];
                    }
                    Assert.AreEqual(1f, sum, 1e-3f, label + ": tổng trọng số 4 xương = 1");
                }
                Assert.Greater(spec.HeadTopY, 0.15f, label);
                Assert.Greater(spec.HeadRadius, 0.03f, label);
                int heads = SpeciesCatalog.Get(c.s).Variant(c.variant).Heads;
                Assert.AreEqual(2 * heads, spec.Eyes.Count, label + ": 2 mắt mỗi đầu");
                foreach (string bone in new[] { SpeciesBones.Root, SpeciesBones.Body, SpeciesBones.Head, SpeciesBones.Jaw, SpeciesBones.Neck,
                                                SpeciesBones.SocketMouth, SpeciesBones.SocketHeadTop, SpeciesBones.SocketBack })
                    Assert.GreaterOrEqual(spec.BoneIndex(bone), 0, label + ": thiếu xương " + bone);
                for (int i = 0; i < spec.Bones.Count; i++)
                    Assert.Less(spec.Bones[i].Parent, i, label + ": xương cha phải đứng trước xương con");
            }
        }

        [Test]
        public void EachSpecies_HasItsOwnSkeleton()
        {
            SculptSpec cat = Spec(Species.Cat, 0, EvolutionStage.Adult, AdultForm.Fire), bird = Spec(Species.Sparrow, 0, EvolutionStage.Adult, AdultForm.Water);
            SculptSpec snake = Spec(Species.Snake, 0, EvolutionStage.Adult, AdultForm.Steel), dragon = Spec(Species.Dragon, 0, EvolutionStage.Adult, AdultForm.Shadow);
            Assert.GreaterOrEqual(cat.BoneIndex(SpeciesBones.LegBL + "_hock"), 0, "mèo: chân sau 4 đốt (đi bằng ngón)");
            Assert.GreaterOrEqual(cat.BoneIndex(SpeciesBones.TailN(5)), 0, "mèo: đuôi 6 đốt");
            Assert.GreaterOrEqual(bird.BoneIndex(SpeciesBones.Tip(SpeciesBones.WingL)), 0, "chim: cánh có chóp");
            Assert.GreaterOrEqual(bird.BoneIndex(SpeciesBones.LegL), 0, "chim: 2 chân");
            Assert.Less(bird.BoneIndex(SpeciesBones.LegFL), 0, "chim không có 4 chân");
            for (int i = 1; i <= 9; i++) Assert.GreaterOrEqual(snake.BoneIndex(SpeciesBones.SpineN(i)), 0, "rắn: 9 đốt sống");
            Assert.Less(snake.BoneIndex(SpeciesBones.LegFL), 0, "rắn không chân");
            Assert.GreaterOrEqual(dragon.BoneIndex(SpeciesBones.WingL + "_fore"), 0, "rồng: cánh màng có cẳng cánh");
            Assert.GreaterOrEqual(dragon.BoneIndex("horn_l"), 0, "rồng: sừng");
            Assert.GreaterOrEqual(dragon.BoneIndex(SpeciesBones.LegFR), 0, "rồng: 4 chân");
            SculptSpec twin = Spec(Species.Snake, 5, EvolutionStage.Adult, AdultForm.Water);
            Assert.GreaterOrEqual(twin.BoneIndex(SpeciesBones.HeadN(2)), 0, "Mãng Xà Hai Đầu: đầu thứ 2");
        }

        [Test]
        public void SkinWeights_FollowTheRightBones()
        {
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon })
            {
                SculptSpec spec = Spec(s, 0, EvolutionStage.Adult, AdultForm.Steel);
                SculptMesh m = Sculptor.Build(spec);
                Vector3 tailTip = spec.Bones[spec.BoneIndex(SpeciesBones.SocketTailTip)].Pos, head = spec.HeadCenter;
                int nearTail = 0, tailOk = 0, nearHead = 0, headOk = 0;
                for (int i = 0; i < m.VertexCount; i++)
                {
                    bool tail = Vector3.Distance(m.Positions[i], tailTip) < 0.05f, h = Vector3.Distance(m.Positions[i], head) < spec.HeadRadius * 0.9f;
                    if (!tail && !h) continue;
                    string top = spec.Bones[m.BoneIndex[i * 4]].Name;
                    if (tail) { nearTail++; if (top.StartsWith(SpeciesBones.Tail + "_", StringComparison.Ordinal) || top == SpeciesBones.SocketTailTip) tailOk++; }
                    if (h) { nearHead++; if (top == SpeciesBones.Head || top == SpeciesBones.Jaw || top.StartsWith("ear_", StringComparison.Ordinal) || top.StartsWith("horn_", StringComparison.Ordinal)) headOk++; }
                }
                Assert.Greater(nearTail, 10, s + ": có đỉnh ở chóp đuôi");
                Assert.Greater(tailOk, nearTail * 0.9f, s + ": da chóp đuôi bám xương đuôi");
                Assert.Greater(nearHead, 25, s + ": có đỉnh quanh đầu");
                Assert.Greater(headOk, nearHead * 0.85f, s + ": da đầu bám xương đầu / hàm");
            }
        }

        [Test]
        public void Proxy_GivesArmorTheNamedParts()
        {
            var meta = new SpeciesBlueprint { Species = Species.Cat, Plan = BodyPlan.Quadruped, Scale = 1f };
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon })
            {
                SpeciesBlueprint b = SculptProxy.Blueprint(Spec(s, 0, EvolutionStage.Adult, AdultForm.Light), meta);
                foreach (string part in new[] { "body_rear", "chest", "head_skull", "neck_seg", SpeciesBones.LegFL + "_shin", SpeciesBones.LegBR + "_shin", SpeciesBones.TailN(2) + "_seg" })
                    Assert.IsTrue(b.Parts.Exists(p => p.Name == part), s + ": thiếu bộ phận " + part);
                Assert.IsNotNull(b.Bone(SpeciesBones.Chest));
                Assert.AreEqual(0f, b.Bone(SpeciesBones.Root).Pos.Length(), 1e-5f);
            }
            SpeciesBlueprint bird = SculptProxy.Blueprint(Spec(Species.Sparrow, 0, EvolutionStage.Adult, AdultForm.Fire), meta);
            foreach (string part in new[] { "body", "breast", "head_skull", SpeciesBones.WingL + "_panel", SpeciesBones.LegR + "_shin" })
                Assert.IsTrue(bird.Parts.Exists(p => p.Name == part), "chim: thiếu " + part);
            SpeciesBlueprint snake = SculptProxy.Blueprint(Spec(Species.Snake, 0, EvolutionStage.Adult, AdultForm.Shadow), meta);
            foreach (string part in new[] { "body_seg", SpeciesBones.SpineN(1) + "_seg", SpeciesBones.SpineN(6) + "_seg", "neck_seg", "head_skull" })
                Assert.IsTrue(snake.Parts.Exists(p => p.Name == part), "rắn: thiếu " + part);
        }

        [Test]
        public void SameDna_SameMesh_FormsLookDifferent()
        {
            SculptMesh a = Sculptor.Build(Spec(Species.Cat, 1, EvolutionStage.Adult, AdultForm.Water, 3));
            SculptMesh b = Sculptor.Build(Spec(Species.Cat, 1, EvolutionStage.Adult, AdultForm.Water, 3));
            Assert.AreEqual(a.VertexCount, b.VertexCount);
            Assert.AreEqual(a.Positions[a.VertexCount / 2], b.Positions[b.VertexCount / 2]);
            Assert.AreEqual(a.Colors[a.VertexCount / 3], b.Colors[b.VertexCount / 3]);
            // cùng con mèo, khác hệ: màu khác hẳn, có / không có phần phát sáng
            SculptMesh fire = Sculptor.Build(Spec(Species.Cat, 1, EvolutionStage.Adult, AdultForm.Fire, 3));
            float GlowShare(SculptMesh m)
            {
                int n = 0;
                foreach (Vector4 c in m.Colors) if (c.W > 0.3f) n++;
                return n / (float)m.VertexCount;
            }
            Assert.Greater(GlowShare(fire), 0.01f, "Mèo Hỏa Ngục: có chỗ phát sáng (chóp đuôi lửa, vằn than hồng)");
            Assert.Less(GlowShare(a), GlowShare(fire), "Mèo Thủy Nguyệt ít phát sáng hơn Mèo Hỏa Ngục");
            Vector4 Avg(SculptMesh m)
            {
                Vector4 s = Vector4.Zero;
                foreach (Vector4 c in m.Colors) s += c;
                return s / m.VertexCount;
            }
            Assert.Greater(Avg(fire).X, Avg(a).X, "lửa đỏ hơn");
            Assert.Greater(Avg(a).Z, Avg(fire).Z, "nước xanh hơn");
        }

        [Test]
        public void OtherSpecies_KeepTheTemporaryModel()
        {
            foreach (SpeciesDef d in SpeciesCatalog.All)
            {
                bool showcase = SpeciesForms.IsShowcase(d.Id);
                Assert.AreEqual(showcase, SpeciesSculpt.Has(d.Id), d.Name);
                SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(1), 1, d.Id, 0), EvolutionStage.Adult, AdultForm.Fire);
                Assert.AreEqual(showcase, spec != null, d.Name + (showcase ? ": có thân da liền" : ": tạm dùng model ghép khối"));
            }
        }

        [Test]
        public void Distance_And_SurfacePoint_AreConsistent()
        {
            SculptSpec spec = Spec(Species.Sparrow, 0, EvolutionStage.Child, AdultForm.None);
            Assert.Less(Sculptor.Distance(spec, spec.HeadCenter), 0f, "tâm đầu ở trong thân");
            Vector3 top = Sculptor.SurfacePoint(spec, spec.HeadCenter, Vector3.UnitY);
            Assert.AreEqual(0f, Sculptor.Distance(spec, top), spec.Cell * 0.5f, "điểm tìm được nằm trên mặt da");
            Assert.Greater(top.Y, spec.HeadCenter.Y);
        }
    }
}
