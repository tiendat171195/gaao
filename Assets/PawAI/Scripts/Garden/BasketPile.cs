using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;

namespace PawAI.Garden
{
    /// <summary>1 quả bày trong giỏ: loại, chỗ (khung giỏ, m), góc xoay, cỡ so với model quả.</summary>
    public readonly struct BasketFruit
    {
        public readonly CropKind Kind;
        public readonly Vector3 At;
        public readonly float Yaw, Tilt, Scale;

        public BasketFruit(CropKind kind, Vector3 at, float yaw, float tilt, float scale)
        {
            Kind = kind;
            At = at;
            Yaw = yaw;
            Tilt = tilt;
            Scale = scale;
        }
    }

    /// <summary>
    /// Xếp quả vào giỏ (24/12, Dat: "giỏ đựng trái cũng đang sai do trái nhỏ quá"; C# thuần): quả to gấp ~1,7 lần trước, chất từ đáy giỏ lên,
    /// quả sau tựa lên quả trước nên ít thì nằm dưới đáy, nhiều thì vun đầy miệng giỏ. Cùng số quả thì luôn xếp như nhau.
    /// </summary>
    public static class BasketPile
    {
        /// <summary>Lòng giỏ (đo trên model Prop_FruitBasket): bán kính trong, mặt đáy, miệng giỏ; quả vun cao tối đa tới Top.</summary>
        public const float Inner = 0.235f, Floor = 0.03f, Mouth = 0.29f, Top = 0.36f;

        /// <summary>Vẽ nhiều nhất bấy nhiêu quả (đủ đầy giỏ).</summary>
        public const int MaxShown = 24;

        /// <summary>Quả trong giỏ to gấp mấy lần model (chỉ số = CropKind: dâu, cà rốt, việt quất, bí ngô). Quả vừa hái bay vào giỏ cũng cỡ này.</summary>
        private static readonly float[] Scales = { 1.5f, 1.6f, 1.6f, 1.7f };

        /// <summary>Bán kính choán chỗ của quả sau khi phóng (m).</summary>
        private static readonly float[] Radii = { 0.077f, 0.085f, 0.078f, 0.136f };

        public static float Scale(CropKind k) => Scales[(int)k];
        public static float Radius(CropKind k) => Radii[(int)k];

        /// <summary>`counts` = số quả từng loại đang có. Loại to xếp trước (nằm dưới), các loại xen kẽ nhau.</summary>
        public static List<BasketFruit> Arrange(IReadOnlyList<int> counts)
        {
            var o = new List<BasketFruit>();
            var left = new int[Scales.Length];
            int total = 0;
            for (int i = 0; i < left.Length && i < counts.Count; i++) total += left[i] = Math.Max(0, counts[i]);
            if (left[(int)CropKind.Pumpkin] > 2) left[(int)CropKind.Pumpkin] = total > left[(int)CropKind.Pumpkin] ? 2 : 4;   // bí to: chừa chỗ cho loại khác
            var order = new List<CropKind>();
            for (; left[(int)CropKind.Pumpkin] > 0; left[(int)CropKind.Pumpkin]--) order.Add(CropKind.Pumpkin);
            while (order.Count < MaxShown)
            {
                bool any = false;
                foreach (CropKind k in new[] { CropKind.Carrot, CropKind.Strawberry, CropKind.Blueberry })
                    if (left[(int)k] > 0 && order.Count < MaxShown)
                    {
                        left[(int)k]--;
                        order.Add(k);
                        any = true;
                    }
                if (!any) break;
            }
            foreach (CropKind k in order)
                if (Place(o, k, out Vector3 at)) o.Add(new BasketFruit(k, at, o.Count * 137.5f % 360f, k == CropKind.Pumpkin ? 8f : 20f + 25f * (o.Count % 3), Scale(k)));
            return o;
        }

        /// <summary>Chỗ thấp nhất còn trống cho quả bán kính r (tựa trên quả đã có, không lòi ra khỏi lòng giỏ).</summary>
        private static bool Place(List<BasketFruit> placed, CropKind kind, out Vector3 at)
        {
            float r = Radius(kind), bestY = float.MaxValue;
            at = default;
            int spin = placed.Count * 5;
            for (int ring = 0; ring <= 4; ring++)
            {
                float d = (Inner - r) * ring / 4f;
                int n = ring == 0 ? 1 : 6 + ring * 3;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + spin * 0.37f) / n * 2f * (float)Math.PI;
                    float x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d, y = Floor + r * 0.9f;
                    foreach (BasketFruit f in placed)
                    {
                        float reach = (r + Radius(f.Kind)) * 0.82f, dx = x - f.At.X, dz = z - f.At.Z, h = reach * reach - dx * dx - dz * dz;   // chạm nhau, lún nhẹ
                        if (h > 0f) y = Math.Max(y, f.At.Y + (float)Math.Sqrt(h));
                    }
                    if (y >= bestY - 1e-4f) continue;
                    bestY = y;
                    at = new Vector3(x, y, z);
                }
            }
            return bestY <= Top;
        }
    }
}
