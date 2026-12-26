using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Bộ xương của 1 thân da liền (Phase 20.4), C# thuần: cây xương lấy từ <see cref="SculptSpec"/> (tư thế nghỉ không xoay, cha luôn đứng trước con),
    /// mỗi frame giữ xoay cục bộ + dời cục bộ của từng xương (đúng thứ Unity gán vào Transform.localRotation / localPosition), tính thuận (FK) ra
    /// vị trí / hướng trong toạ độ model, và giải IK 2 đốt để bàn chân đặt đúng chỗ (bám đất khi bước, co lại khi nằm, giơ lên khi cào).
    /// Toạ độ model: gốc ở mặt đất dưới thân, Y lên, mặt thú nhìn +Z.
    /// </summary>
    public sealed class CreatureRig
    {
        public readonly int Count;
        public readonly string[] Names;
        public readonly int[] Parent;

        /// <summary>Vị trí khớp lúc nghỉ (toạ độ model).</summary>
        public readonly Vector3[] Rest;

        /// <summary>Kết quả: xoay cục bộ (so với cha; nghỉ = không xoay) + dời cục bộ so với chỗ nghỉ (toạ độ của cha).</summary>
        public readonly Quaternion[] Local;
        public readonly Vector3[] Offset;

        /// <summary>FK: vị trí + hướng của từng khớp trong toạ độ model.</summary>
        public readonly Vector3[] WorldPos;
        public readonly Quaternion[] WorldRot;

        private readonly Dictionary<string, int> _index = new Dictionary<string, int>();

        public CreatureRig(SculptSpec spec)
        {
            Count = spec.Bones.Count;
            Names = new string[Count];
            Parent = new int[Count];
            Rest = new Vector3[Count];
            Local = new Quaternion[Count];
            Offset = new Vector3[Count];
            WorldPos = new Vector3[Count];
            WorldRot = new Quaternion[Count];
            for (int i = 0; i < Count; i++)
            {
                SculptBone b = spec.Bones[i];
                Names[i] = b.Name;
                Parent[i] = b.Parent;
                Rest[i] = b.Pos;
                _index[b.Name] = i;
            }
            Reset();
            Fk();
        }

        /// <summary>Chỉ số xương theo tên (−1 = không có).</summary>
        public int this[string name] => name != null && _index.TryGetValue(name, out int i) ? i : -1;

        public bool Has(string name) => _index.ContainsKey(name);

        /// <summary>Về tư thế nghỉ.</summary>
        public void Reset()
        {
            for (int i = 0; i < Count; i++)
            {
                Local[i] = Quaternion.Identity;
                Offset[i] = Vector3.Zero;
            }
        }

        /// <summary>Tính thuận cả cây (cha trước con).</summary>
        public void Fk()
        {
            for (int i = 0; i < Count; i++) FkBone(i);
        }

        /// <summary>Tính thuận 1 xương từ cha (cha phải tính rồi).</summary>
        public void FkBone(int i)
        {
            int p = Parent[i];
            if (p < 0)
            {
                WorldRot[i] = Local[i];
                WorldPos[i] = Rest[i] + Offset[i];
                return;
            }
            WorldRot[i] = Quaternion.Normalize(WorldRot[p] * Local[i]);
            WorldPos[i] = WorldPos[p] + Rotate(WorldRot[p], Rest[i] - Rest[p] + Offset[i]);
        }

        /// <summary>Tính thuận xương i và mọi con cháu (con cháu nằm sau i trong danh sách).</summary>
        public void FkFrom(int i)
        {
            if (i < 0) return;
            FkBone(i);
            for (int k = i + 1; k < Count; k++)
                if (IsBelow(k, i)) FkBone(k);
        }

        public bool IsBelow(int k, int ancestor)
        {
            for (int p = Parent[k]; p >= 0; p = Parent[p])
                if (p == ancestor) return true;
            return false;
        }

        /// <summary>Hướng của cha (toạ độ model).</summary>
        public Quaternion ParentRot(int i) => i >= 0 && Parent[i] >= 0 ? WorldRot[Parent[i]] : Quaternion.Identity;

        /// <summary>Đặt hướng (toạ độ model) cho xương i: đổi ra xoay cục bộ theo hướng cha hiện tại.</summary>
        public void SetWorldRot(int i, Quaternion world)
        {
            if (i < 0) return;
            Local[i] = Quaternion.Normalize(Inv(ParentRot(i)) * world);
            WorldRot[i] = world;
        }

        /// <summary>Cộng thêm xoay cục bộ (độ, quanh trục của cha) — như J.Set của hoạt cảnh cũ nhưng cộng dồn.</summary>
        public void Turn(int i, float pitch, float yaw, float roll)
        {
            if (i < 0) return;
            Local[i] = Quaternion.Normalize(Euler(pitch, yaw, roll) * Local[i]);
        }

        public void Turn(int i, Quaternion q)
        {
            if (i < 0) return;
            Local[i] = Quaternion.Normalize(q * Local[i]);
        }

        /// <summary>Độ dài đoạn từ xương a tới xương b lúc nghỉ.</summary>
        public float Length(int a, int b) => a < 0 || b < 0 ? 0f : (Rest[b] - Rest[a]).Length();

        /// <summary>
        /// IK 2 đốt: đặt khớp cuối `end` (con của `mid`, con của `upper`) vào `target`, khớp giữa gập về phía `pole` (vd khuỷu chân trước gập ra sau,
        /// gối chân sau gập ra trước). Với tới không được thì duỗi thẳng về phía mục tiêu. `endWorld` = hướng mong muốn của khớp cuối (bàn chân phẳng
        /// trên đất...) trộn theo `endWeight`. FK của cha `upper` phải tính xong trước khi gọi.
        /// `soft` &gt; 0 = gối mềm (26/12): duỗi tới còn chừng đó phần thì chậm dần, không bao giờ khoá thẳng đơ cái rụp như chân gỗ.
        /// </summary>
        public void Ik2(int upper, int mid, int end, Vector3 target, Vector3 pole, Quaternion endWorld, float endWeight = 1f, float soft = 0f)
        {
            if (upper < 0 || mid < 0 || end < 0) return;
            FkBone(upper);
            Quaternion wp = ParentRot(upper);
            Vector3 a = WorldPos[upper];
            Vector3 u0 = Rest[mid] - Rest[upper], l0 = Rest[end] - Rest[mid];
            float l1 = u0.Length(), l2 = l0.Length();
            if (l1 < 1e-5f || l2 < 1e-5f) return;
            Vector3 d = target - a;
            float len = d.Length();
            Vector3 dir = len > 1e-6f ? d / len : Vector3.Normalize(Rotate(wp, u0 + l0));
            float zone = soft * (l1 + l2), from = l1 + l2 - zone;
            if (zone > 1e-5f && len > from) len = from + zone * (1f - MathF.Exp((from - len) / zone));
            float dist = Clamp(len, Math.Abs(l1 - l2) * 1.02f + 1e-4f, (l1 + l2) * 0.9995f);
            Vector3 p = pole - dir * Vector3.Dot(pole, dir);
            if (p.LengthSquared() < 1e-8f)
            {
                p = Vector3.Cross(dir, Rotate(wp, Vector3.UnitX));
                if (p.LengthSquared() < 1e-8f) p = Vector3.Cross(dir, Vector3.UnitZ);
            }
            p = Vector3.Normalize(p);
            float cosA = Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
            float sinA = MathF.Sqrt(Math.Max(0f, 1f - cosA * cosA));
            Vector3 m = a + dir * (cosA * l1) + p * (sinA * l1);
            Vector3 e = a + dir * dist;

            Quaternion wu = Quaternion.Normalize(FromTo(Rotate(wp, u0), m - a) * wp);
            Local[upper] = Quaternion.Normalize(Inv(wp) * wu);
            WorldRot[upper] = wu;
            Offset[mid] = Vector3.Zero;
            FkBone(mid);
            Quaternion wm = Quaternion.Normalize(FromTo(Rotate(wu, l0), e - WorldPos[mid]) * wu);
            Local[mid] = Quaternion.Normalize(Inv(wu) * wm);
            WorldRot[mid] = wm;
            Offset[end] = Vector3.Zero;
            FkBone(end);
            Quaternion we = Slerp(wm, endWorld, endWeight);
            Local[end] = Quaternion.Normalize(Inv(wm) * we);
            WorldRot[end] = we;
        }

        /// <summary>Ma trận da của từng xương (giống SkinnedMeshRenderer: bindpose = dời ngược vị trí nghỉ) — để công cụ xem trước / test bọc da.</summary>
        public Matrix4x4[] SkinMatrices(Matrix4x4 rootWorld)
        {
            var m = new Matrix4x4[Count];
            for (int i = 0; i < Count; i++)
                m[i] = Matrix4x4.CreateTranslation(-Rest[i]) * Matrix4x4.CreateFromQuaternion(WorldRot[i]) * Matrix4x4.CreateTranslation(WorldPos[i]) * rootWorld;
            return m;
        }
    }
}
