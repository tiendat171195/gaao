using System.Numerics;

namespace PawFit.Pet
{
    /// <summary>
    /// Bọc da theo xương bằng C# thuần (giống hệt SkinnedMeshRenderer trộn 4 xương) — để công cụ xem trước dựng ảnh từng tư thế
    /// và test kiểm tra chân chạm đất / không rách da mà không cần Unity (Phase 20.4).
    /// </summary>
    public static class MotionSkin
    {
        /// <summary>Ma trận cả thân (toạ độ model, chưa nhân cỡ hiện): co giãn → xoay → dời, như Transform "Visual" trong Unity.</summary>
        public static Matrix4x4 RootMatrix(CreatureMotion cm)
        {
            float k = cm.Scale > 1e-4f ? cm.Scale : 1f;
            return Matrix4x4.CreateScale(cm.RootScale) * Matrix4x4.CreateFromQuaternion(cm.RootRot) * Matrix4x4.CreateTranslation(cm.RootPos / k);
        }

        /// <summary>Đỉnh + pháp tuyến sau khi bọc da theo tư thế hiện tại của rig (toạ độ model).</summary>
        public static void Apply(SculptMesh m, CreatureRig rig, Matrix4x4 root, Vector3[] pos, Vector3[] nrm)
        {
            Matrix4x4[] skin = rig.SkinMatrices(root);
            for (int v = 0; v < m.VertexCount; v++)
            {
                Vector3 acc = Vector3.Zero, an = Vector3.Zero;
                for (int k = 0; k < 4; k++)
                {
                    float w = m.BoneWeight[v * 4 + k];
                    if (w <= 0f) continue;
                    Matrix4x4 s = skin[m.BoneIndex[v * 4 + k]];
                    acc += Vector3.Transform(m.Positions[v], s) * w;
                    an += Vector3.TransformNormal(m.Normals[v], s) * w;
                }
                pos[v] = acc;
                if (nrm != null) nrm[v] = an.LengthSquared() > 1e-12f ? Vector3.Normalize(an) : m.Normals[v];
            }
        }

        /// <summary>Ma trận da của 1 xương (để đặt mắt / phụ kiện theo tư thế).</summary>
        public static Matrix4x4 BoneMatrix(CreatureRig rig, int bone, Matrix4x4 root) =>
            Matrix4x4.CreateTranslation(-rig.Rest[bone]) * Matrix4x4.CreateFromQuaternion(rig.WorldRot[bone]) * Matrix4x4.CreateTranslation(rig.WorldPos[bone]) * root;
    }
}
