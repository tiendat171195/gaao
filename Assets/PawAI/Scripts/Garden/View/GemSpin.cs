using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Đá chọn hệ sống động trên giao diện (Dat 2/1): khối đá mài của <see cref="GemCut"/> xoay thong thả, mặt cắt bắt đèn thì nở tia sáng, quanh đá có bụi lấp lánh.
    /// 1 viên = tự xoay; cả bộ = 5 viên vừa tự xoay vừa chạy vòng quanh nhau. Mỗi cái là 1 lưới, 1 tấm ảnh chung, không nhận chạm.
    /// </summary>
    public sealed class GemSpin : MaskableGraphic
    {
        private static readonly AdultForm[] RingOrder = { AdultForm.Light, AdultForm.Water, AdultForm.Shadow, AdultForm.Steel, AdultForm.Fire };

        private GemCut _one;
        private bool _sway;
        private float _size, _ring, _born, _dim = 1f, _seed;
        private bool _dark, _drawn;
        private VertexHelper _vh;
        private readonly float[] _depth = new float[5];
        private readonly int[] _sort = new int[5];

        public override Texture mainTexture => Atlas();

        /// <summary>1 viên đá.</summary>
        /// <param name="size">Cỡ như <see cref="Ui.Disc"/> để thay thẳng vào chỗ icon cũ.</param>
        /// <param name="dark">Nằm trên nhung sẫm: có quầng sáng; trên giấy sáng thì tia lấp lánh phải viền vàng mới thấy.</param>
        public static GemSpin Single(Transform parent, AdultForm f, float size, Vector2 anchor, Vector2 pos, bool dark, bool on = true)
        {
            GemSpin g = Create(parent, size, anchor, pos, dark, on);
            g._one = GemCut.Of(f);
            g._seed = (int)f * 1.26f;   // mỗi hệ 1 nhịp: không viên nào quay cạnh cùng lúc
            return g;
        }

        /// <summary>Ngọc Mắt Mèo: mài mặt như đá nhưng chỉ nghiêng qua nghiêng lại (con ngươi mèo luôn nhìn ra), không quầng, ít tia. Dưới đá 1 bậc, trên vật phẩm thường 1 bậc.</summary>
        public static GemSpin CatEye(Transform parent, float size, Vector2 anchor, Vector2 pos, bool on = true)
        {
            GemSpin g = Create(parent, size, anchor, pos, false, on);
            g._one = GemCut.CatEye;
            g._sway = true;
            g._seed = (pos.y + parent.parent.localPosition.x) * 0.004f;   // 3 gói Ngọc cạnh nhau không nghiêng y hệt nhau
            return g;
        }

        /// <summary>Cả 5 viên chạy vòng. `wide` = nửa bề ngang của vòng.</summary>
        public static GemSpin Ring(Transform parent, float size, float wide, Vector2 anchor, Vector2 pos, bool dark, bool on = true)
        {
            GemSpin g = Create(parent, size, anchor, pos, dark, on);
            g._ring = wide;
            return g;
        }

        private static GemSpin Create(Transform parent, float size, Vector2 anchor, Vector2 pos, bool dark, bool on)
        {
            RectTransform rt = Ui.Node(parent, "Gem");
            Ui.Place(rt, anchor, pos, new Vector2(size, size));
            var g = rt.gameObject.AddComponent<GemSpin>();
            g.raycastTarget = false;
            g.color = Color.white;
            g._size = size * 0.58f;
            g._dark = dark;
            g._dim = on ? 1f : 0.45f;
            g._born = Time.unscaledTime;
            return g;
        }

        private void Update()
        {
            if (_drawn && canvasRenderer.cull) return;   // đang cuộn khuất: khỏi dựng lại
            _drawn = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _vh = vh;
            float t = Mathf.Max(0f, Time.unscaledTime - _born), grow = GemMotion.Grow(t);
            if (_ring <= 0f) Stone(_one, new Vector2(0f, Mathf.Sin(t * 1.5f + _seed) * _size * 0.035f), _size * grow, t, _seed, 1f);
            else
            {
                for (int i = 0; i < 5; i++)
                {
                    _sort[i] = i;
                    _depth[i] = Mathf.Cos(Angle(i, t));
                }
                Array.Sort(_depth, _sort);
                if (_dark) Dab(Vector2.zero, _ring * 3.2f, _size * 3.4f, 0f, new Color(1f, 0.84f, 0.5f, 0.20f * _dim), Cell.Glow);
                for (int k = 0; k < 5; k++)
                {
                    int i = _sort[k];
                    float a = Angle(i, t), near = _depth[k] * 0.5f + 0.5f;
                    var at = new Vector2(Mathf.Sin(a) * _ring * grow, (0.5f - near) * _size * 0.62f + Mathf.Sin(t * 1.5f + i * 1.3f) * _size * 0.03f);
                    Stone(GemCut.Of(RingOrder[i]), at, _size * (0.62f + 0.38f * near) * grow, t, i * 1.26f, 0.72f + 0.28f * near);
                }
            }
            _vh = null;
        }

        private static float Angle(int i, float t)
        {
            float spin = 1f - Mathf.Clamp01(t / GemMotion.Entrance);
            return (i / 5f + t / 11f + spin * spin * spin) * Mathf.PI * 2f;
        }

        /// <summary>1 viên: quầng → bóng → thân đá → tia sáng.</summary>
        private void Stone(GemCut cut, Vector2 at, float r, float t, float seed, float light)
        {
            if (r < 1f) return;
            Color tone = Tone(cut, 0.66f);
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 1.3f + seed);
            if (_dark) Dab(at, r * (3.5f + 0.25f * breath), r * (3.5f + 0.25f * breath), 0f, new Color(tone.r, tone.g, tone.b, (0.42f + 0.14f * breath) * light * _dim), Cell.Glow);
            else Dab(at + new Vector2(0f, -r * 1.12f), r * 1.7f, r * 0.42f, 0f, new Color(0.35f, 0.2f, 0.08f, 0.34f * _dim), Cell.Glow);

            cut.Build(_sway ? GemMotion.Sway(t, seed) : GemMotion.Yaw(t, seed * 0.5f), GemMotion.Tilt(t, seed), 1.7f / r);
            int b = _vh.currentVertCount;
            Uv(Cell.Solid, out float u0, out float u1, out float v0, out float v1);
            var uv = new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f);
            List<GemVert> v = cut.Verts;
            for (int i = 0; i < v.Count; i++)
            {
                GemVert p = v[i];
                _vh.AddVert(new Vector3(at.x + p.X * r, at.y + p.Y * r, 0f), new Color(p.R * light, p.G * light, p.B * light, p.A * _dim), uv);
            }
            List<int> q = cut.Tris;
            for (int i = 0; i + 2 < q.Count; i += 3) _vh.AddTriangle(b + q[i], b + q[i + 1], b + q[i + 2]);

            if (_dim < 1f) return;   // món đang khóa: xoay nhưng không khoe
            List<GemFlash> hot = cut.Flashes;
            int best = -1;
            for (int i = 0; i < hot.Count; i++) if (best < 0 || hot[i].Power > hot[best].Power) best = i;
            if (best >= 0) Twinkle(at + new Vector2(hot[best].X, hot[best].Y) * r, r * (0.5f + 0.75f * hot[best].Power), hot[best].Power * light, t * 24f);
            for (int k = 0; k < (_sway ? 1 : 4); k++)   // bụi lấp lánh: mỗi chấm sống 1 nhịp rồi nhảy sang chỗ khác quanh viên đá
            {
                float life = 1.5f + k * 0.37f, x = t / life + k * 0.29f + seed, n = Mathf.Floor(x), on = (x - n) * 2.1f;
                if (on >= 1f) continue;
                float pick = Hash(n * 3.1f + k * 17.7f + seed), far = 0.55f + 0.62f * Hash(n * 7.3f + k * 5.9f), pulse = Mathf.Sin(on * Mathf.PI);
                var p = new Vector2(Mathf.Cos(pick * 6.283f), Mathf.Sin(pick * 6.283f)) * (far * r);
                Twinkle(at + p, r * (0.26f + 0.30f * Hash(n + k)) * pulse, pulse * light, on * 40f);
            }
        }

        private static float Hash(float x)
        {
            x = Mathf.Sin(x * 12.9898f) * 43758.547f;
            return x - Mathf.Floor(x);
        }

        private static Color Tone(GemCut cut, float t)
        {
            System.Numerics.Vector3 c = cut.Tint(t);
            return new Color(c.X, c.Y, c.Z);
        }

        /// <summary>Tia 4 cánh: nhân trắng, viền vàng ấm để nền giấy sáng vẫn thấy.</summary>
        private void Twinkle(Vector2 at, float size, float k, float deg)
        {
            if (k <= 0.02f) return;
            Dab(at, size * 1.25f, size * 1.25f, 0f, _dark ? new Color(1f, 0.93f, 0.74f, 0.42f * k) : new Color(1f, 0.74f, 0.2f, 0.5f * k), Cell.Glow);
            if (!_dark) Dab(at, size * 1.5f, size * 1.5f, deg, new Color(0.96f, 0.62f, 0.08f, 0.9f * k), Cell.Star);
            Dab(at, size * (_dark ? 1.5f : 1.1f), size * (_dark ? 1.5f : 1.1f), deg, new Color(1f, 1f, 1f, k), Cell.Star);
        }

        // ------------------------------------------------------------------ ảnh chung

        private enum Cell { Solid = 0, Glow = 1, Star = 2 }

        private const int S = 64, W = S * 3;
        private static Texture2D _atlas;

        private void Dab(Vector2 at, float w, float h, float deg, Color c, Cell cell)
        {
            if (c.a <= 0.004f || w <= 0.3f || h <= 0.3f) return;
            float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            Vector2 x = new Vector2(cs, sn) * (w * 0.5f), y = new Vector2(-sn, cs) * (h * 0.5f);
            Uv(cell, out float u0, out float u1, out float v0, out float v1);
            int b = _vh.currentVertCount;
            _vh.AddVert(at - x - y, c, new Vector2(u0, v0));
            _vh.AddVert(at - x + y, c, new Vector2(u0, v1));
            _vh.AddVert(at + x + y, c, new Vector2(u1, v1));
            _vh.AddVert(at + x - y, c, new Vector2(u1, v0));
            _vh.AddTriangle(b, b + 1, b + 2);
            _vh.AddTriangle(b, b + 2, b + 3);
        }

        private static void Uv(Cell cell, out float u0, out float u1, out float v0, out float v1)
        {
            int k = (int)cell;
            u0 = (k * S + 0.5f) / W;
            u1 = ((k + 1) * S - 0.5f) / W;
            v0 = 0.5f / S;
            v1 = (S - 0.5f) / S;
        }

        private static Texture2D Atlas()
        {
            if (_atlas != null) return _atlas;
            var px = new Color32[W * S];
            for (int k = 0; k < 3; k++)
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                        px[y * W + k * S + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(Mask((Cell)k, (x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f)) * 255f));
            _atlas = new Texture2D(W, S, TextureFormat.RGBA32, false) { name = "GemAtlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _atlas.SetPixels32(px);
            _atlas.Apply(false, true);
            return _atlas;
        }

        private static float Mask(Cell cell, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (cell == Cell.Solid) return 1f;
            if (cell == Cell.Glow)
            {
                float f = Mathf.Clamp01(1f - r);
                return f * f * (3f - 2f * f);
            }
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);   // tia 4 cánh thon dài
            float arm = Mathf.Clamp01(1f - ax) * Mathf.Clamp01(1f - ay / (0.085f * (1.02f - ax) + 0.004f)) + Mathf.Clamp01(1f - ay) * Mathf.Clamp01(1f - ax / (0.085f * (1.02f - ay) + 0.004f));
            float core = Mathf.Clamp01(1f - r * 4.2f);
            return arm + core;
        }
    }
}
