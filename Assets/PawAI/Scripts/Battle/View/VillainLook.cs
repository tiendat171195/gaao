using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bé nhiễm bóng (Leo tháp, GDD G52): cùng model thú như bé thường nhưng trông dữ tợn — lông tối ngả tím, mắt đỏ rực, khói tím
    /// bốc quanh chân, gai bóng trên lưng; boss to hơn + quầng đỏ. Chỉ đổi hình (bản sao vật liệu), không đụng model / prefab gốc.
    /// Mắt + khói vẽ mỗi frame bằng GlowFx (<see cref="Draw"/>), gọi từ DuelFx.
    /// </summary>
    public static class VillainLook
    {
        private static readonly Color Shade = new Color(0.22f, 0.12f, 0.3f, 1f);
        private static readonly Color Eye = new Color(4f, 0.35f, 0.25f, 1f);
        private static readonly Color Smoke = new Color(0.55f, 0.2f, 0.85f, 1f);

        /// <summary>Tô tối + thêm gai bóng; boss to hơn. Gọi 1 lần sau khi dựng HunterView của đối thủ.</summary>
        public static void Apply(HunterView v, bool boss)
        {
            if (v == null) return;
            var seen = new HashSet<Material>();
            foreach (Renderer r in v.Body.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null || !MatColor.Has(m)) continue;
                    if (!seen.Contains(m))
                    {
                        m = new Material(m);   // bản riêng: bé của người chơi / vườn không đổi màu
                        MatColor.Set(m, Color.Lerp(MatColor.Get(m), Shade, 0.5f));
                        seen.Add(m);
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            // gai bóng dọc lưng
            Transform spikes = Prim.Group(v.Body, "ShadowSpikes", new Vector3(0f, 0.62f, -0.08f));
            for (int i = 0; i < 4; i++)
                Prim.Make(PrimitiveType.Cube, spikes, new Vector3(0f, 0.02f * i, -0.11f * i), new Vector3(0.06f, 0.16f - 0.025f * i, 0.06f),
                          new Color(0.18f, 0.08f, 0.26f), smoothness: 0.6f, rotation: Quaternion.Euler(-25f, 45f, 0f));
            if (boss) v.transform.localScale = Vector3.one * 1.25f;
        }

        /// <summary>Mỗi frame: 2 mắt đỏ rực, khói tím dưới chân (boss thêm quầng đỏ nhấp nháy).</summary>
        public static void Draw(GlowFx g, HunterView v, bool boss, float clock, float dt, ref float acc)
        {
            if (g == null || v == null) return;
            float k = boss ? 1.25f : 1f;
            Vector3 fwd = v.Forward, side = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 eyes = v.Center + Vector3.up * 0.18f * k + fwd * 0.3f * k;
            float flick = 0.85f + 0.15f * Mathf.Sin(clock * 9f);
            g.Draw(new Glow { Pos = eyes + side * 0.08f * k, Size = 0.13f * k, Color = Eye * flick, Opacity = 0.9f });
            g.Draw(new Glow { Pos = eyes - side * 0.08f * k, Size = 0.13f * k, Color = Eye * flick, Opacity = 0.9f });
            Vector3 feet = v.transform.position + Vector3.up * 0.05f;
            g.Draw(new Glow { Pos = feet, Size = 1.5f * k, Color = GlowFx.Hdr(Smoke, 0.6f), Facing = GlowFacing.Ground, Opacity = 0.22f });
            if (boss)
                g.Draw(new Glow { Pos = feet, Size = 2.2f * (1f + 0.05f * Mathf.Sin(clock * 5f)), Color = new Color(2.4f, 0.3f, 0.3f), Shape = GlowShape.Ring,
                                  Facing = GlowFacing.Ground, Angle = clock * 40f, Opacity = 0.3f });
            for (int n = MoveFx.Rate(ref acc, boss ? 14f : 8f, dt); n > 0; n--)
                g.Emit(new Glow
                {
                    Pos = feet + MoveFx.Jitter(0.35f * k), Vel = Vector3.up * Random.Range(0.4f, 0.9f), Color = GlowFx.Hdr(Smoke, 0.5f), EndColor = new Color(0.1f, 0.05f, 0.15f),
                    Size = 0.25f * k, EndSize = 0.5f * k, Life = 0.9f, FadeIn = 0.2f, Opacity = 0.3f,
                });
        }
    }
}
