using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// 3 loại quái dựng bằng code (Heo Rừng, Thủ Lĩnh Heo Rừng, Người Đá Pha Lê) thay khối hộp: lưới hợp lệ, đủ xương cho MonsterView lắc / đi / đánh,
    /// chân chạm đất, cao đúng như thẻ máu và vòng canh đỡ đang tính, mặt quay về +X, đủ nhẹ cho máy Android tầm trung.
    /// </summary>
    public class MonsterSculptTests
    {
        private static IEnumerable<(MonsterKind kind, int region)> Cases()
        {
            for (int r = 0; r < 5; r++) yield return (MonsterKind.Boar, r);
            yield return (MonsterKind.BoarChief, 0);
            yield return (MonsterKind.CrystalGolem, 0);
        }

        [Test]
        public void Meshes_AreValid_AndLightEnoughForPhones()
        {
            foreach ((MonsterKind kind, int region) in Cases())
            {
                string label = kind + "/" + region;
                SculptMesh m = MonsterSculpt.MeshFor(kind, region);
                Assert.IsNotNull(m, label);
                Assert.That(m.TriangleCount, Is.InRange(600, 16000), label);
                Assert.Less(m.VertexCount, 32000, label);
                Assert.AreEqual(m.VertexCount, m.Normals.Length, label);
                Assert.AreEqual(m.VertexCount, m.Colors.Length, label);
                Assert.AreEqual(m.VertexCount, m.Surface.Length, label);
                Assert.AreEqual(m.VertexCount * 4, m.BoneIndex.Length, label);
                foreach (int t in m.Triangles) Assert.That(t, Is.InRange(0, m.VertexCount - 1), label);
                for (int i = 0; i < m.VertexCount; i++)
                {
                    Vector3 p = m.Positions[i];
                    Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z), label + ": đỉnh hỏng");
                    Assert.That(m.Normals[i].Length(), Is.InRange(0.97f, 1.03f), label + ": pháp tuyến");
                    float sum = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        Assert.That(m.BoneIndex[i * 4 + k], Is.InRange(0, m.Spec.Bones.Count - 1), label);
                        Assert.GreaterOrEqual(m.BoneWeight[i * 4 + k], 0f, label);
                        sum += m.BoneWeight[i * 4 + k];
                    }
                    Assert.AreEqual(1f, sum, 1e-3f, label + ": tổng trọng số = 1");
                }
            }
        }

        [Test]
        public void StandsOnTheGround_AtTheHeightTheGameExpects_FacingForward()
        {
            foreach ((MonsterKind kind, int region) in Cases())
            {
                string label = kind + "/" + region;
                SculptMesh m = MonsterSculpt.MeshFor(kind, region);
                float lo = float.MaxValue, hi = float.MinValue, x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                foreach (Vector3 p in m.Positions)
                {
                    lo = Math.Min(lo, p.Y);
                    hi = Math.Max(hi, p.Y);
                    x0 = Math.Min(x0, p.X);
                    x1 = Math.Max(x1, p.X);
                    z0 = Math.Min(z0, p.Z);
                    z1 = Math.Max(z1, p.Z);
                }
                float want = MonsterModelCatalog.Height(kind, 1f);
                Assert.That(lo, Is.InRange(-0.12f, 0.08f), label + ": chân chạm đất");
                Assert.That(hi, Is.InRange(want * 0.7f, want * 1.35f), label + ": cao gần bằng số MonsterView dùng để đặt thẻ máu");
                Assert.AreEqual(z0, -z1, (z1 - z0) * 0.25f, label + ": cân 2 bên");
                if (kind == MonsterKind.CrystalGolem) continue;
                Assert.Greater(x1 - x0, (z1 - z0) * 1.2f, label + ": heo dài theo hướng nhìn X");
            }
        }

        [Test]
        public void HasTheBonesThatMonsterViewMoves()
        {
            foreach ((MonsterKind kind, int region) in Cases())
            {
                SculptMesh m = MonsterSculpt.MeshFor(kind, region);
                var need = new List<string> { MonsterSculpt.Body };
                if (kind == MonsterKind.CrystalGolem) need.AddRange(new[] { MonsterSculpt.Leg(0), MonsterSculpt.Leg(1), MonsterSculpt.Arm(0), MonsterSculpt.Arm(1) });
                else need.AddRange(new[] { MonsterSculpt.Leg(0), MonsterSculpt.Leg(1), MonsterSculpt.Leg(2), MonsterSculpt.Leg(3), MonsterSculpt.Tail });
                foreach (string bone in need)
                {
                    int at = m.Spec.BoneIndex(bone);
                    Assert.GreaterOrEqual(at, 0, kind + ": thiếu xương " + bone);
                    bool used = false;
                    for (int i = 0; i < m.BoneIndex.Length && !used; i++) used = m.BoneIndex[i] == at && m.BoneWeight[i] > 0.5f;
                    Assert.IsTrue(used, kind + ": xương " + bone + " không có da nào bám");
                }
            }
        }

        [Test]
        public void EachRegionHasItsOwnFur_ChiefDoesNot()
        {
            SculptMesh a = MonsterSculpt.MeshFor(MonsterKind.Boar, 0), b = MonsterSculpt.MeshFor(MonsterKind.Boar, 2);
            float far = 0f;
            for (int i = 0; i < Math.Min(a.Colors.Length, b.Colors.Length); i++) far = Math.Max(far, Vector4.Distance(a.Colors[i], b.Colors[i]));
            Assert.Greater(far, 0.05f, "heo rừng mỗi vùng 1 màu lông");
            Assert.AreSame(MonsterSculpt.MeshFor(MonsterKind.BoarChief, 0), MonsterSculpt.MeshFor(MonsterKind.BoarChief, 3), "đầu đàn chỉ dựng 1 lần");
            Assert.AreSame(a, MonsterSculpt.MeshFor(MonsterKind.Boar, 0), "dựng rồi thì dùng lại");
            Assert.DoesNotThrow(() => MonsterSculpt.MeshFor(MonsterKind.Boar, 99));
        }

        [Test]
        public void OnlyKindsWithoutAModel_AreSculpted_AndWarmingAFloorCoversItsSummons()
        {
            foreach (MonsterKind k in (MonsterKind[])Enum.GetValues(typeof(MonsterKind)))
            {
                if (MonsterSculpt.Has(k)) continue;
                Assert.IsNull(MonsterSculpt.MeshFor(k, 0), k + " dùng model ngoài");
                Assert.IsTrue(MonsterSculpt.Ready(k, 0), k + " không phải đợi");
            }
            TowerFloor chief = TowerBook.Get(30);
            Assert.AreEqual(MonsterKind.BoarChief, chief.MonsterKind);
            MonsterSculpt.Warm(chief);
            MonsterSculpt.Warm((TowerFloor)null);
            Assert.IsNotNull(MonsterSculpt.MeshFor(MonsterKind.BoarChief, chief.Theme.Arena));
            Assert.IsTrue(MonsterSculpt.Ready(MonsterKind.BoarChief, chief.Theme.Arena));
        }
    }
}
