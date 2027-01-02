using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Thông số cho shader PawAI/ModelSkin từ <see cref="CoatLook"/> + khung mắt (C# thuần). Game (ModelDress) và công cụ xem trước
    /// (Tools/PetPreview) cùng dùng danh sách này nên ảnh kiểm tra đúng với cái game vẽ.
    /// </summary>
    public sealed class CoatProps
    {
        public struct Item
        {
            public string Name;
            public Vector4 Value;

            /// <summary>Màu sRGB (Unity: SetColor tự đổi sang tuyến tính).</summary>
            public bool IsColor;

            /// <summary>1 số (SetFloat).</summary>
            public bool IsFloat;
        }

        public readonly List<Item> Items = new List<Item>();

        /// <summary>Khung toạ độ nghỉ của shader (UV3): (p − Center) / Half, w = độ cao 0..1. Đo trên lưới GỐC, trước khi nắn.</summary>
        public struct RestFrame
        {
            public Vector3 Center;
            public float Half, MinY, Height;

            public Vector4 Of(Vector3 p)
            {
                Vector3 n = (p - Center) / Half;
                float h = (p.Y - MinY) / Height;
                return new Vector4(n, h < 0f ? 0f : h > 1f ? 1f : h);
            }

            /// <summary>
            /// Râu gen cũ chìa ra trước mõm nên từng nằm trong khung đo; cắt râu thì khung ngắn lại và mảng tam thể trượt đi vài xen-ti-mét. Bé đang nuôi không được
            /// đổi hoa văn sau khi cập nhật, nên giữ khung cũ: (tâm lệch x, y, z; nửa cỡ) theo chiều cao. Model mới không có ở đây = đo thẳng trên lưới.
            /// </summary>
            private static Vector4 Kept(string model)
            {
                switch (model)
                {
                    case "Cat_Adult_Fire": return new Vector4(-0.0049f, 0f, 0.024f, 0.024f);
                    case "Cat_Adult_Water": return new Vector4(0f, 0f, 0.0255f, 0.0255f);
                    case "Cat_Adult_Light": return new Vector4(0f, 0f, 0.0036f, 0.0036f);
                    case "Cat_Adult_Shadow": return new Vector4(-0.0013f, 0f, 0.012f, 0.012f);
                    case "Cat_Ultimate_Shadow": return new Vector4(0f, 0f, 0.0052f, 0.0052f);
                    default: return Vector4.Zero;
                }
            }

            public static RestFrame Measure(IReadOnlyList<Vector3> pos, string model = null)
            {
                var min = new Vector3(float.MaxValue);
                var max = new Vector3(float.MinValue);
                for (int i = 0; i < pos.Count; i++)
                {
                    min = Vector3.Min(min, pos[i]);
                    max = Vector3.Max(max, pos[i]);
                }
                Vector3 s = max - min;
                Vector4 k = Kept(model) * s.Y;
                return new RestFrame
                {
                    Center = (min + max) * 0.5f + new Vector3(k.X, k.Y, k.Z),
                    Half = Math.Max(1e-4f, Math.Max(s.X, Math.Max(s.Y, s.Z)) * 0.5f + k.W),
                    MinY = min.Y,
                    Height = Math.Max(1e-4f, s.Y),
                };
            }
        }

        public static CoatProps For(CoatLook l, MorphAnchors a, RestFrame rest)
        {
            var p = new CoatProps();
            p.Num("_HasCoat", 1f);
            p.Color("_FurColor", l.Fur);
            p.Color("_LightColor", l.Light);
            p.Color("_MarkColor", l.Mark);
            p.Color("_PointColor", l.Point);
            p.Color("_PatchA", l.PatchA);
            p.Color("_PatchB", l.PatchB);
            p.Vec("_CoatAmt", l.LightAmt, l.Stripes, l.Spots, l.Mask);
            p.Vec("_PointAmt", l.Paws, l.Ears, l.Tail, l.Blaze);
            p.Vec("_PatchAmt", l.PatchAmtA, l.PatchAmtB, l.PatchSeed, l.PatchScale);
            p.Color("_Blush", l.Blush, l.BlushAmt);
            p.Color("_WarPaint", l.WarPaint, l.PaintAmt);
            p.Num("_Depth", l.Depth);
            p.Num("_FuzzScale", l.Fuzz);
            if (a?.Eyes == null || a.Eyes.Length != 2)
            {
                p.Num("_EyeOn", 0f);
                return p;
            }
            p.Num("_EyeOn", 1f);
            for (int e = 0; e < 2; e++)
            {
                MorphAnchors.Eye eye = a.Eyes[e];
                Vector3 n = Vector3.Normalize(eye.Normal);
                Vector3 up = Vector3.Normalize(eye.Up - n * Vector3.Dot(eye.Up, n));
                Vector4 c = rest.Of(eye.Center);
                p.Vec("_EyePos" + e, c.X, c.Y, c.Z, rest.Half / Math.Max(1e-5f, WidthOf(eye, a.EyeGap) * l.EyeSize));
                p.Vec("_EyeUp" + e, up.X, up.Y, up.Z, e == 0 ? -1f : 1f);
                p.Vec("_EyeNrm" + e, n.X, n.Y, n.Z, AspectOf(eye));
            }
            p.Color("_Iris0", l.IrisL);
            p.Color("_Iris1", l.IrisR);
            p.Vec("_EyeShape", l.EyeTop, l.EyeBottom, l.EyeTilt, l.EyeBrow);
            p.Vec("_EyeLook", l.Pupil, l.Iris, l.Liner, l.Catchlight);
            p.Num("_EyeGlow", l.EyeGlow);
            Vector4 nose = rest.Of(a.Nose);
            p.Vec("_NosePos", nose.X, nose.Y, nose.Z, rest.Half / Math.Max(1e-5f, a.EyeGap * l.NoseSize));
            p.Color("_NoseColor", l.Nose, a.EyeGap * l.NoseSize / HeadRig.FaceSize(a.EyeGap));
            return p;
        }

        /// <summary>Nửa bề ngang khe mắt / khoảng cách 2 mắt của mèo thật. Model gen mỗi con một cỡ mắt (0,25 – 0,37), nên kéo hết về gần số này.</summary>
        public const float EyeWidth = 0.222f;

        /// <summary>Nửa bề ngang khe mắt vẽ: chủ yếu theo chuẩn, giữ lại chút khác nhau của model.</summary>
        public static float WidthOf(MorphAnchors.Eye e, float gap) => 0.85f * EyeWidth * gap + 0.15f * Math.Min(e.A, 0.3f * gap);

        /// <summary>Cao / rộng của mắt vẽ: gần chuẩn mèo thật, không dẹt theo mắt hé của vài model.</summary>
        public static float AspectOf(MorphAnchors.Eye e) => 0.5f * 0.78f + 0.5f * Math.Max(0.62f, Math.Min(0.9f, e.B / Math.Max(1e-5f, e.A)));

        private void Num(string name, float v) => Items.Add(new Item { Name = name, Value = new Vector4(v, 0f, 0f, 0f), IsFloat = true });
        private void Vec(string name, float x, float y, float z, float w) => Items.Add(new Item { Name = name, Value = new Vector4(x, y, z, w) });
        private void Color(string name, PetColor c, float a = 1f) => Items.Add(new Item { Name = name, Value = new Vector4(c.R, c.G, c.B, a), IsColor = true });
    }
}
