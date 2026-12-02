using System.Numerics;

namespace PawFit.Pet
{
    /// <summary>
    /// Bản vẽ trung gian cho thân da liền (Phase 20): đúng bộ xương mới + các bộ phận có tên (body_rear, chest, head_skull, breast, body,
    /// &lt;chân&gt;_shin, &lt;cánh&gt;_panel, &lt;xương&gt;_seg) lấy từ các khối đất nặn — để code cũ đọc bản vẽ (giáp bám người, chỗ gắn hiệu ứng, phụ kiện)
    /// đặt đồ đúng mặt da mới. Số liệu chung (loài, dáng thân, cỡ, màu, hệ) chép từ bản vẽ thường của con đó.
    /// </summary>
    public static class SculptProxy
    {
        public static SpeciesBlueprint Blueprint(SculptSpec spec, SpeciesBlueprint meta)
        {
            var b = new SpeciesBlueprint
            {
                Species = meta.Species, Plan = meta.Plan, VariantIndex = meta.VariantIndex, Name = spec.Name ?? meta.Name, Element = meta.Element,
                Features = meta.Features, Stage = meta.Stage, Shape = meta.Shape, Heads = meta.Heads, Scale = meta.Scale, HeadTopY = spec.HeadTopY,
            };
            foreach (var kv in meta.Colors) b.Colors[kv.Key] = kv.Value;
            foreach (SculptBone sb in spec.Bones)
            {
                Vector3 parentPos = sb.Parent >= 0 ? spec.Bones[sb.Parent].Pos : Vector3.Zero;
                b.Bones.Add(new BoneSpec { Name = sb.Name, Parent = sb.Parent >= 0 ? spec.Bones[sb.Parent].Name : null, Pos = sb.Pos - parentPos });
            }
            foreach (Blob x in spec.Blobs)
            {
                if (string.IsNullOrEmpty(x.Name) || x.Subtract || x.Bone < 0 || x.Bone >= spec.Bones.Count) continue;
                SculptBone bone = spec.Bones[x.Bone];
                if (x.Shape == BlobShape.Ellipsoid)
                {
                    b.Parts.Add(new PartSpec { Name = x.Name, Bone = bone.Name, Shape = PartShape.Sphere, Pos = x.A - bone.Pos, Size = x.Radii * 2f, Color = ColorSlot.Main });
                    continue;
                }
                Vector3 d = x.B - x.A;
                float dia = x.RA + x.RB;
                b.Parts.Add(new PartSpec
                {
                    Name = x.Name, Bone = bone.Name, Shape = PartShape.Capsule, Pos = (x.A + x.B) * 0.5f - bone.Pos, Euler = BlueprintBuilder.AlignY(d),
                    Size = new Vector3(dia, d.Length() + dia * 0.5f, dia * (x.Squash < 0.999f ? x.Squash : 1f)), Color = ColorSlot.Main,
                });
            }
            return b;
        }
    }
}
