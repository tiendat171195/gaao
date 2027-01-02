using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Khăn tắm lau khô lông cho bé (17/12; làm lại 26/12, Dat: "Làm lại model khăn lau sau khi tắm xong luôn nhé. Đang không thật"), C# thuần:
    ///   * <see cref="Sheet"/>: mặt khăn 2 lớp có bề dày + mép may tròn, dựng lại mỗi khung hình từ vải thật (<see cref="TowelCloth"/>);
    ///   * <see cref="Folded"/>: khăn gấp tư đặt trên cỏ, mép gấp tròn quay ra trước, thấy từng lớp vải ở cạnh bên;
    ///   * <see cref="Design"/>: màu + dải dệt + viền may (alpha = chỗ có vòng bông), <see cref="Terry"/>: vòng sợi bông của khăn (ảnh lặp liền).
    /// U = bề dài khăn (vắt ngang lưng bé), V = bề rộng khăn (dọc sống lưng).
    /// </summary>
    public static class TowelGen
    {
        /// <summary>Khổ khăn chuẩn (m) cho bé có nửa bề ngang thân 0,1 m; View phóng theo thân bé.</summary>
        public const float Width = 0.62f, Length = 0.44f;   // 2/1/2027 (Dat: "khăn trùm lên bé nhiều hơn"), trước là 0,46 × 0,29

        /// <summary>Nửa bề ngang thân ứng với khổ khăn chuẩn.</summary>
        public const float BodyHalf = 0.1f;

        /// <summary>Bề dày khăn kể cả vòng bông.</summary>
        public const float Thick = 0.0075f;

        /// <summary>Vòng bông cao bấy nhiêu trên mặt vải (các lớp vỏ của shader khăn mọc ra tới đây).</summary>
        public const float Pile = 0.0042f;

        /// <summary>1 ô ảnh vòng bông phủ bấy nhiêu mét khăn.</summary>
        public const float TerryTile = 0.05f;

        /// <summary>Dải dệt trang trí: từ mép vào (phần của bề dài khăn).</summary>
        public const float BandFrom = 0.085f, BandTo = 0.155f;

        /// <summary>Viền may quanh khăn (phần của bề dài / bề rộng).</summary>
        public const float HemU = 0.022f, HemV = 0.02f;

        /// <summary>1 loại khăn: khổ, bề dày, vòng bông (m, bé có nửa bề ngang thân 0,1 m), độ ẩm 0..1 (sẫm + ánh nước nhẹ, nặng hơn).</summary>
        public sealed class Style
        {
            public string Name;
            public float Width, Length, Thick, Pile, Damp;

            /// <summary>Khăn trùm: dài từ mông tới vai, 2 góc trước ôm vòng qua vai (false = khăn mặt nhỏ vắt ngang lưng).</summary>
            public bool Wrap;

            /// <summary>Chăn chần bông: mỗi ô phồng lên, số ô ngang × dọc (0 = vải phẳng).</summary>
            public int CellsU, CellsV;
            public Func<float, float, Vector4> Paint;
        }

        /// <summary>Khăn tắm lau khô: to, bông dày, trùm từ mông tới vai. Nền xanh + dải dệt kem: nổi hẳn trên lông kem của bé và trên cỏ (khăn kem cũ chìm vào màu lông).</summary>
        public static readonly Style Bath = new Style { Name = "TowelDesign", Width = Width, Length = Length, Thick = Thick, Pile = Pile, Wrap = true, Paint = Paint };

        /// <summary>Khăn tắm vàng nắng cho bé lông xanh, tím (khăn xanh trên lông xanh thì lại khó thấy).</summary>
        public static readonly Style BathSun = new Style { Name = "TowelSun", Width = Width, Length = Length, Thick = Thick, Pile = Pile, Wrap = true, Paint = (u, v) => Paint(u, v, Sun, SunDeep) };

        /// <summary>Khăn tắm hợp với màu lông (sRGB) của bé: màu nào nổi hơn.</summary>
        public static Style BathFor(float r, float g, float b) => b > r + 0.04f ? BathSun : Bath;

        /// <summary>Khăn ấm lau người lúc bé ốm (27/12, Dat: "Đổi luôn khăn ấm"): khăn mặt nhỏ hơn, màu cam đào, nhúng nước ấm vắt ráo nên bông xẹp, thêu dấu chân.</summary>
        public static readonly Style Warm = new Style { Name = "TowelWarm", Width = 0.38f, Length = 0.25f, Thick = 0.0062f, Pile = 0.0028f, Damp = 1f, Paint = PaintWarm };

        /// <summary>Chăn đắp lúc bé ốm nằm ngủ (27/12, Dat: "Đổi luôn cái chăn"): chăn chần bông cam ấm, đầu chăn gập viền kem, thêu dấu chân ở các ô so le.</summary>
        public static readonly Style Blanket = new Style { Name = "SickBlanket", Width = 0.82f, Length = 0.64f, Thick = 0.019f, Pile = 0.0032f, CellsU = 8, CellsV = 6, Paint = PaintBlanket };

        private static readonly Vector3 Body = Srgb("#6FB1DE"), Hem = Srgb("#F3EADB"), Band = Srgb("#F7F0E2"), BandLight = Srgb("#4E93C6"), Line = Srgb("#F7F0E2");
        private static readonly Vector3 Sun = Srgb("#F3BE49"), SunDeep = Srgb("#D98A2F");

        // ------------------------------------------------------------------ ảnh

        /// <summary>Màu khăn (sRGB) + alpha = độ cao vòng bông (0 = chỗ dệt phẳng: dải trang trí, viền may).</summary>
        public static TexData Design(Style style = null, int w = 512, int h = 256)
        {
            style = style ?? Bath;
            var t = new TexData(style.Name, w, h);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Vector4 c = style.Paint((x + 0.5f) / w, (y + 0.5f) / h);
                t.Set(x, y, c.X, c.Y, c.Z, c.W);
            }
            return t;
        }

        /// <summary>Màu (sRGB) + độ cao vòng bông tại (u, v) 0..1.</summary>
        public static Vector4 Paint(float u, float v) => Paint(u, v, Body, BandLight);

        private static Vector4 Paint(float u, float v, Vector3 main, Vector3 motif)
        {
            float e = Math.Min(u, 1f - u), f = Math.Min(v, 1f - v);
            // sợi nhuộm không đều 1 chút: mảng rất nhạt, không thấy ô
            float blot = TextureGen.PNoise(u * 7f, v * 4f, 64, 21) * 0.6f + TextureGen.PNoise(u * 19f, v * 11f, 64, 22) * 0.4f;
            Vector3 c = main * (0.97f + 0.05f * blot);
            float pile = 1f;
            float s = (e - BandFrom) / (BandTo - BandFrom);
            if (s > -0.42f && s < -0.2f || s > 1.2f && s < 1.42f)   // 2 đường chỉ mảnh 2 bên dải, vẫn là vòng bông
                c = Line;
            if (s >= 0f && s <= 1f)   // dải dệt phẳng: nền kem, hàng quả trám cùng màu khăn ở giữa
            {
                pile = 0f;
                c = Band * (0.95f + 0.08f * Saw(v * 64f));
                float row = Math.Abs(s - 0.5f) * 2f, dia = Math.Abs(Saw(v * 11f) * 2f - 1f);
                if (row * 1.5f + dia < 0.78f && row * 1.5f + dia > 0.3f) c = motif;
                if (row > 0.72f && row < 0.86f) c = motif;
            }
            if (e < HemU || f < HemV)   // viền may gấp đôi: vải trơn, có đường chỉ
            {
                pile = 0f;
                float d = e < HemU ? e / HemU : 1f;
                float g = f < HemV ? f / HemV : 1f;
                float k = Math.Min(d, g);
                bool alongU = g < d;
                c = Hem * (0.96f + 0.05f * Saw((alongU ? u * 150f : v * 90f)));
                if (k > 0.62f && k < 0.82f && Saw(alongU ? u * 60f : v * 38f) > 0.3f) c = Hem * 0.86f;
            }
            else pile *= Step(0f, 0.012f, Math.Min((e - HemU) * 1.6f, f - HemV));   // vòng bông thấp dần sát viền
            return new Vector4(c, pile);
        }

        private static readonly Vector3 Peach = Srgb("#F6B48C"), PeachHem = Srgb("#FBE3CC"), Coral = Srgb("#DD6A4B"), Milk = Srgb("#FFF1E0");

        /// <summary>Khăn ấm: cam đào, viền kem, 2 vạch kem mảnh và 1 dấu chân mèo thêu màu san hô gần mỗi đầu khăn (buông xuống hông là thấy).</summary>
        public static Vector4 PaintWarm(float u, float v)
        {
            float e = Math.Min(u, 1f - u), f = Math.Min(v, 1f - v);
            float blot = TextureGen.PNoise(u * 7f, v * 5f, 64, 31) * 0.6f + TextureGen.PNoise(u * 19f, v * 12f, 64, 32) * 0.4f;
            Vector3 c = Peach * (0.95f + 0.08f * blot);
            float pile = 1f;
            if (e > 0.052f && e < 0.064f || e > 0.074f && e < 0.08f)
            {
                c = Milk;
                pile = 0f;
            }
            // dấu chân: x = từ gan bàn chân ra ngón (ngón quay lên phía lưng), theo mét khăn
            float x = (e - 0.17f) * Warm.Width, y = (v - 0.5f) * Warm.Length;
            float paw = Blob(x + 0.006f, y, 0.0135f, 0.0175f);
            for (int t = -1; t <= 1; t += 2)
                paw = Math.Min(paw, Math.Min(Blob(x - 0.0165f, y - 0.0085f * t, 0.0085f, 0.0062f), Blob(x - 0.0065f, y - 0.0215f * t, 0.0078f, 0.0058f)));
            if (paw < 1f)
            {
                c = Coral * (0.9f + 0.16f * Saw((x + y) * 420f));   // chỉ thêu xiên
                pile = 0f;
            }
            if (e < 0.026f || f < 0.03f)
            {
                c = PeachHem * (0.96f + 0.05f * Saw(e < 0.026f ? v * 80f : u * 130f));
                float k = Math.Min(e / 0.026f, f / 0.03f);
                if (k > 0.6f && k < 0.82f && Saw(e < 0.026f ? v * 32f : u * 50f) > 0.3f) c = Coral;   // đường may chỉ san hô
                pile = 0f;
            }
            return new Vector4(c, pile);
        }

        private static readonly Vector3 Quilt = Srgb("#E58B45"), QuiltDeep = Srgb("#C9662F"), Cream = Srgb("#FFF0D8"), PawCream = Srgb("#FBD9A8");

        /// <summary>Đầu chăn (v lớn) từ đây trở lên là mặt trong màu kem gập ra.</summary>
        public const float CuffFrom = 5f / 6f;

        /// <summary>Chăn chần bông: ô vuông phồng, đường chần lún, dấu chân thêu ở ô so le, đầu chăn màu kem.</summary>
        public static Vector4 PaintBlanket(float u, float v)
        {
            Style s = Blanket;
            float blot = TextureGen.PNoise(u * 9f, v * 7f, 64, 41) * 0.6f + TextureGen.PNoise(u * 23f, v * 18f, 64, 42) * 0.4f;
            bool cuff = v > CuffFrom;
            Vector3 c = (cuff ? Cream : Quilt) * (0.95f + 0.07f * blot);
            float pile = 1f, a = u * s.CellsU, b = v * s.CellsV;
            float ex = Math.Abs(a - (float)Math.Round(a)) * s.Width / s.CellsU, ey = Math.Abs(b - (float)Math.Round(b)) * s.Length / s.CellsV;   // cách đường chần (m)
            int iu = (int)a, iv = (int)b;
            if (!cuff && (iu + iv) % 2 == 0)
            {
                float x = (Saw(b) - 0.46f) * s.Length / s.CellsV, y = (Saw(a) - 0.5f) * s.Width / s.CellsU;
                float paw = Blob(x + 0.008f, y, 0.0125f, 0.016f);
                for (int t = -1; t <= 1; t += 2)
                    paw = Math.Min(paw, Math.Min(Blob(x - 0.0135f, y - 0.0078f * t, 0.0078f, 0.0056f), Blob(x - 0.0045f, y - 0.0195f * t, 0.0072f, 0.0052f)));
                if (paw < 1f)
                {
                    c = PawCream * (0.93f + 0.1f * Saw((x + y) * 420f));
                    pile = 0.15f;
                }
            }
            float line = Math.Min(ex, ey);
            if (line < 0.0032f && (!cuff || ey < ex))
            {
                c = Vector3.Lerp(cuff ? Cream * 0.86f : QuiltDeep, c, 0.35f * line / 0.0032f);
                pile = 0f;
            }
            if (cuff && v < CuffFrom + 0.014f) (c, pile) = (QuiltDeep, 0f);   // nẹp giữa 2 màu
            float hem = Math.Min(Math.Min(u, 1f - u) * s.Width, Math.Min(v, 1f - v) * s.Length);
            if (hem < 0.011f) (c, pile) = ((cuff ? Cream * 0.93f : QuiltDeep) * (0.96f + 0.05f * Saw((u + v) * 90f)), 0f);   // viền bọc mép
            return new Vector4(c, pile);
        }

        private static float Blob(float x, float y, float a, float b) => x * x / (a * a) + y * y / (b * b);

        private const int Loops = 22;

        /// <summary>
        /// Ảnh vòng bông lặp liền: R = độ cao vòng sợi, G = ngọn vòng sáng (sợi lật), B = mảng bông ngả hướng (to, mềm), A = sợi con lông tơ.
        /// </summary>
        public static TexData Terry(int size = 256)
        {
            var t = new TexData("TowelTerry", size, size);
            var at = new Vector2[Loops * Loops];
            var dir = new Vector2[at.Length];
            var tall = new float[at.Length];
            var rnd = new Random(77);
            for (int i = 0; i < at.Length; i++)
            {
                at[i] = new Vector2(i % Loops + 0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.75f, i / Loops + 0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.75f);
                double a = rnd.NextDouble() * Math.PI;
                dir[i] = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                tall[i] = 0.62f + 0.38f * (float)rnd.NextDouble();
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float gx = (x + 0.5f) / size * Loops, gy = (y + 0.5f) / size * Loops;
                int cx = (int)gx, cy = (int)gy;
                float best = 0f, tip = 0f;
                for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                {
                    int ix = (cx + i + Loops) % Loops, iy = (cy + j + Loops) % Loops, n = iy * Loops + ix;
                    float dx = gx - (at[n].X + (cx + i - ix)), dy = gy - (at[n].Y + (cy + j - iy));
                    float along = dx * dir[n].X + dy * dir[n].Y, side = -dx * dir[n].Y + dy * dir[n].X;
                    float q = along * along / 0.9f + side * side / 0.34f;   // vòng sợi dài gấp rưỡi bề ngang, mỗi vòng 1 hướng
                    if (q >= 1f) continue;
                    float b = (float)Math.Sqrt(1f - q) * tall[n];
                    if (b <= best) continue;
                    best = b;
                    tip = Math.Max(0f, 1f - q * 1.8f) * (0.7f + 0.3f * (float)Math.Sin(along * 9f + n));   // sợi xoắn
                }
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float lay = TextureGen.PNoise(u * 3f, v * 3f, 3, 5) * 0.55f + TextureGen.PNoise(u * 7f, v * 7f, 7, 6) * 0.45f;
                float fuzz = TextureGen.PNoise(u * 64f, v * 64f, 64, 9);
                t.Set(x, y, best, tip, lay, fuzz);
            }
            return t;
        }

        // ------------------------------------------------------------------ mặt khăn đang rủ

        /// <summary>
        /// Mặt khăn dựng từ lưới hạt của <see cref="TowelCloth"/>: chèn thêm điểm cong giữa các hạt, 2 mặt + mép tròn. Đỉnh, UV, tam giác cố định;
        /// chỉ <see cref="Fill"/> vị trí + pháp tuyến mỗi khung hình.
        /// </summary>
        public sealed class Sheet
        {
            public const int Fu = TowelCloth.Nu * 2 - 1, Fv = TowelCloth.Nv * 2 - 1;
            private const int Face = Fu * Fv, Ring = 2 * (Fu + Fv) - 4;

            public readonly MeshData Mesh = new MeshData("Towel");
            private readonly Vector3[] _p = new Vector3[Face], _n = new Vector3[Face];
            private readonly int[] _ring = new int[Ring];
            private readonly float[] _puff;   // chăn chần: mặt trên phồng thêm bấy nhiêu lần nửa bề dày

            public Sheet(Style style = null)
            {
                if (style != null && style.CellsU > 0)
                {
                    _puff = new float[Face];
                    for (int i = 0; i < Fu; i++)
                    for (int k = 0; k < Fv; k++)
                    {
                        double a = Math.Sin(Math.PI * style.CellsU * i / (Fu - 1.0)), b = Math.Sin(Math.PI * style.CellsV * k / (Fv - 1.0));
                        _puff[i * Fv + k] = 1.7f * (float)Math.Sqrt(Math.Abs(a * b));
                    }
                }
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < Fu; i++)
                    for (int k = 0; k < Fv; k++) Vertex(i, k, side);
                int n = 0;
                for (int i = 0; i < Fu - 1; i++) _ring[n++] = i * Fv;
                for (int k = 0; k < Fv - 1; k++) _ring[n++] = (Fu - 1) * Fv + k;
                for (int i = Fu - 1; i > 0; i--) _ring[n++] = i * Fv + Fv - 1;
                for (int k = Fv - 1; k > 0; k--) _ring[n++] = k;
                for (int r = 0; r < Ring; r++) Vertex(_ring[r] / Fv, _ring[r] % Fv, 0);
                for (int i = 0; i < Fu - 1; i++)
                for (int k = 0; k < Fv - 1; k++)
                {
                    int a = i * Fv + k, b = a + 1, c = a + Fv + 1, d = a + Fv;
                    Mesh.AddQuad(SceneryMat.Solid, a, b, c, d);
                    Mesh.AddQuad(SceneryMat.Solid, Face + a, Face + d, Face + c, Face + b);
                }
                for (int r = 0; r < Ring; r++)
                {
                    int q = (r + 1) % Ring, m0 = 2 * Face + r, m1 = 2 * Face + q;
                    Mesh.AddQuad(SceneryMat.Solid, _ring[r], _ring[q], m1, m0);
                    Mesh.AddQuad(SceneryMat.Solid, m0, m1, Face + _ring[q], Face + _ring[r]);
                }
            }

            private void Vertex(int i, int k, int side)
            {
                float u = i / (Fu - 1f), v = k / (Fv - 1f);
                // UV1 = mét trên khăn (để vòng bông không bị kéo giãn), z = mặt dưới
                Mesh.AddVertex(Vector3.Zero, Vector3.UnitY, Vector4.One, new Vector2(u, v), new Vector4(u, v, side, 0f));
            }

            /// <summary>Dựng lại vị trí + pháp tuyến từ vải. `thick` = bề dày khăn (m), `pin` + `shrink`: thu nhỏ quanh 1 điểm lúc hiện ra / cất đi.</summary>
            public void Fill(TowelCloth cloth, float thick, Vector3 pin = default, float shrink = 1f)
            {
                Vector3[] q = cloth.Pos;
                for (int i = 0; i < TowelCloth.Nu; i++)
                for (int k = 0; k < TowelCloth.Nv; k++) _p[2 * i * Fv + 2 * k] = q[TowelCloth.At(i, k)];
                for (int i = 0; i < Fu; i += 2)   // chèn điểm giữa theo đường cong qua 4 hạt: nếp vải tròn, không gãy góc
                    for (int k = 1; k < Fv; k += 2) _p[i * Fv + k] = Mid(i * Fv + k, 1, k, Fv);
                for (int k = 0; k < Fv; k++)
                    for (int i = 1; i < Fu; i += 2) _p[i * Fv + k] = Mid(i * Fv + k, Fv, i, Fu);
                for (int i = 0; i < Fu; i++)
                for (int k = 0; k < Fv; k++)
                {
                    int a = i * Fv + k;
                    Vector3 du = _p[Math.Min(Fu - 1, i + 1) * Fv + k] - _p[Math.Max(0, i - 1) * Fv + k];
                    Vector3 dv = _p[i * Fv + Math.Min(Fv - 1, k + 1)] - _p[i * Fv + Math.Max(0, k - 1)];
                    Vector3 n = Vector3.Cross(dv, du);
                    float l = n.Length();
                    _n[a] = l > 1e-10f ? n / l : Vector3.UnitY;
                }
                float half = thick * 0.5f;
                for (int a = 0; a < Face; a++)
                {
                    Vector3 p = _p[a], n = _n[a];
                    Set(a, pin + (p + n * (half * (_puff != null ? 1f + _puff[a] : 1f)) - pin) * shrink, n);
                    Set(Face + a, pin + (p - n * half - pin) * shrink, -n);
                }
                if (_puff != null) PuffNormals();
                for (int r = 0; r < Ring; r++)
                {
                    int a = _ring[r], i = a / Fv, k = a % Fv;
                    Vector3 o = _p[a] - _p[Math.Max(1, Math.Min(Fu - 2, i)) * Fv + Math.Max(1, Math.Min(Fv - 2, k))];
                    o -= _n[a] * Vector3.Dot(o, _n[a]);
                    float l = o.Length();
                    o = l > 1e-8f ? o / l : Vector3.UnitX;
                    Set(2 * Face + r, pin + (_p[a] + o * half * 1.1f - pin) * shrink, o);
                    // mép trên / dưới ngả pháp tuyến ra ngoài: viền nhìn tròn, không sắc như giấy
                    Mesh.Nrm[a] = Vector3.Normalize(_n[a] + o * 0.6f);
                    Mesh.Nrm[Face + a] = Vector3.Normalize(o * 0.6f - _n[a]);
                }
            }

            /// <summary>Pháp tuyến mặt trên theo các ô bông phồng.</summary>
            private void PuffNormals()
            {
                for (int i = 1; i < Fu - 1; i++)
                for (int k = 1; k < Fv - 1; k++)
                {
                    int a = i * Fv + k;
                    Vector3 n = Vector3.Cross(Mesh.Pos[a + 1] - Mesh.Pos[a - 1], Mesh.Pos[a + Fv] - Mesh.Pos[a - Fv]);
                    float l = n.Length();
                    if (l > 1e-10f) Mesh.Nrm[a] = n / l;
                }
            }

            private void Set(int v, Vector3 p, Vector3 n)
            {
                Mesh.Pos[v] = p;
                Mesh.Nrm[v] = n;
            }

            private Vector3 Mid(int a, int step, int i, int n)
            {
                Vector3 l = _p[a - step], r = _p[a + step];
                if (i < 3 || i > n - 4) return (l + r) * 0.5f;
                return (l + r) * 0.5625f - (_p[a - 3 * step] + _p[a + 3 * step]) * 0.0625f;
            }
        }

        // ------------------------------------------------------------------ khăn gấp

        /// <summary>1 lớp vải trong chồng khăn gấp dày bấy nhiêu (m, khăn chuẩn).</summary>
        public const float FoldLayer = 0.0125f;

        /// <summary>Bề dày cả chồng khăn gấp tư.</summary>
        public const float FoldHeight = FoldLayer * 4f;

        /// <summary>Chiều sâu chồng khăn gấp (trước ra sau).</summary>
        public const float FoldDepth = Width / 4f;

        /// <summary>
        /// Chỗ của điểm (u, v) trên khăn lúc gấp tư: gốc = giữa đáy chồng khăn, Z+ = phía trước (mép gấp to, tròn), X = bề rộng khăn.
        /// Đi theo mặt vải: lớp trên cùng (từ sau ra trước) → vòng to phía trước → lớp dưới cùng → vòng nhỏ phía sau → lớp 2 → vòng nhỏ phía trước → lớp 3.
        /// </summary>
        public static Vector3 FoldPoint(float u, float v, out Vector3 normal)
        {
            const float t = FoldLayer, d = FoldDepth;
            const float big = 1.5f * t, small = 0.5f * t;   // bán kính vòng gấp
            float zf = d * 0.5f - big, zb = -d * 0.5f + small;   // chỗ bắt đầu cong phía trước / sau
            float flat = zf - zb, a1 = (float)Math.PI * big, a2 = (float)Math.PI * small;
            float total = 4f * flat + a1 + 2f * a2;
            float s = Clamp(u) * total, y, z, ny, nz;
            if (s < flat)   // lớp trên cùng, mặt phải ngửa lên
            {
                (z, y, nz, ny) = (zb + s, 3.5f * t, 0f, 1f);
            }
            else if ((s -= flat) < a1)
            {
                float a = s / big;
                (nz, ny) = ((float)Math.Sin(a), (float)Math.Cos(a));
                (z, y) = (zf + nz * big, 2f * t + ny * big);
            }
            else if ((s -= a1) < flat)
            {
                (z, y, nz, ny) = (zf - s, 0.5f * t, 0f, -1f);
            }
            else if ((s -= flat) < a2)   // vòng nhỏ phía sau, cuốn ngược lên lớp 2: mặt phải quay vào trong
            {
                float a = s / small;
                (nz, ny) = (-(float)Math.Sin(a), -(float)Math.Cos(a));
                (z, y) = (zb + nz * small, 1f * t + ny * small);
            }
            else if ((s -= a2) < flat)
            {
                (z, y, nz, ny) = (zb + s, 1.5f * t, 0f, 1f);
            }
            else if ((s -= flat) < a2)
            {
                float a = s / small;
                (z, y) = (zf + (float)Math.Sin(a) * small, 2f * t - (float)Math.Cos(a) * small);
                nz = -(float)Math.Sin(a);
                ny = (float)Math.Cos(a);
            }
            else
            {
                s -= a2;
                (z, y, nz, ny) = (zf - s, 2.5f * t, 0f, -1f);
            }
            float x = (Clamp(v) - 0.5f) * Length;
            // khăn mềm: mặt trên phồng nhẹ rồi trũng ở 2 đầu, mép xếp so le vài mm, gợn
            float h = y / FoldHeight, e = Math.Abs(x) / (Length * 0.5f);
            float wave = (float)(Math.Sin(x * 31f + 1.3f) + 0.6f * Math.Sin(x * 57f + z * 40f));
            y += h * (0.0022f * wave - 0.007f * e * e * e) + h * 0.004f * (1f - 4f * z * z / (d * d));
            x += 0.0035f * (float)Math.Sin(y * 420f + 0.8f) * e;
            z += 0.0016f * (float)Math.Sin(x * 44f + y * 90f);
            normal = new Vector3(0f, ny, nz);
            return new Vector3(x, y, z);
        }

        /// <summary>Khăn gấp tư đặt trên cỏ (gốc = giữa đáy).</summary>
        public static MeshData Folded()
        {
            var m = new MeshData("TowelFolded");
            const int nu = 96, nv = 22;
            var p = new Vector3[nu + 1, nv + 1];
            var n = new Vector3[nu + 1, nv + 1];
            for (int i = 0; i <= nu; i++)
                for (int k = 0; k <= nv; k++) p[i, k] = FoldPoint(FoldU(i / (float)nu), k / (float)nv, out n[i, k]);
            for (int i = 0; i <= nu; i++)
            for (int k = 0; k <= nv; k++)
            {
                Vector3 du = p[Math.Min(nu, i + 1), k] - p[Math.Max(0, i - 1), k], dv = p[i, Math.Min(nv, k + 1)] - p[i, Math.Max(0, k - 1)];
                Vector3 c = Vector3.Cross(du, dv);
                if (c.LengthSquared() < 1e-14f) continue;
                c = Vector3.Normalize(c);
                n[i, k] = Vector3.Dot(c, n[i, k]) < 0f ? -c : c;
            }
            const float half = FoldLayer * 0.47f;
            int[,] top = new int[nu + 1, nv + 1], bot = new int[nu + 1, nv + 1];
            for (int side = 0; side < 2; side++)
                for (int i = 0; i <= nu; i++)
                for (int k = 0; k <= nv; k++)
                {
                    float u = FoldU(i / (float)nu), v = k / (float)nv, sg = side == 0 ? 1f : -1f;
                    // khe giữa các lớp tối dần vào trong (bóng khe)
                    int id = m.AddVertex(p[i, k] + n[i, k] * (half * sg), n[i, k] * sg, Vector4.One, new Vector2(u, v), new Vector4(u, v, side, Shade(u, side, p[i, k])));
                    if (side == 0) top[i, k] = id;
                    else bot[i, k] = id;
                }
            for (int i = 0; i < nu; i++)
            for (int k = 0; k < nv; k++)
            {
                Quad(m, top[i, k], top[i, k + 1], top[i + 1, k + 1], top[i + 1, k]);
                Quad(m, bot[i, k], bot[i + 1, k], bot[i + 1, k + 1], bot[i, k + 1]);
            }
            // mép vải: 2 cạnh bên (thấy 4 lớp chồng nhau) + 2 đầu khăn, phồng tròn ra ngoài
            for (int k = 0; k <= nv; k += nv)
            {
                var outward = new Vector3(k == 0 ? -1f : 1f, 0f, 0f);
                int last = -1;
                for (int i = 0; i <= nu; i++)
                {
                    float u = FoldU(i / (float)nu);
                    int c = m.AddVertex(p[i, k] + outward * half * 0.9f, outward, Vector4.One, new Vector2(u, k / (float)nv), new Vector4(u, k / (float)nv, 0f, 0f));
                    if (i > 0)
                    {
                        Quad(m, top[i - 1, k], top[i, k], c, last);
                        Quad(m, last, c, bot[i, k], bot[i - 1, k]);
                    }
                    last = c;
                }
            }
            for (int i = 0; i <= nu; i += nu)
            {
                Vector3 o = Vector3.Normalize(p[i, 0] - p[i == 0 ? 1 : nu - 1, 0]);
                int last = -1;
                for (int k = 0; k <= nv; k++)
                {
                    float v = k / (float)nv;
                    int c = m.AddVertex(p[i, k] + o * half * 0.9f, o, Vector4.One, new Vector2(i / (float)nu, v), new Vector4(i / (float)nu, v, 0f, 0f));
                    if (k > 0)
                    {
                        Quad(m, top[i, k - 1], top[i, k], c, last);
                        Quad(m, last, c, bot[i, k], bot[i, k - 1]);
                    }
                    last = c;
                }
            }
            return m;
        }

        /// <summary>Chia điểm dọc đường gấp: dày ở các vòng cong, thưa ở lớp phẳng.</summary>
        private static float FoldU(float i)
        {
            const float t = FoldLayer, d = FoldDepth, big = 1.5f * t, small = 0.5f * t;
            float flat = d - big - small, a1 = (float)Math.PI * big, a2 = (float)Math.PI * small, total = 4f * flat + a1 + 2f * a2;
            float[] len = { flat, a1, flat, a2, flat, a2, flat }, share = { 14f, 20f, 10f, 14f, 10f, 14f, 14f };
            float at = i * 96f, s = 0f;
            for (int k = 0; k < len.Length; k++)
            {
                if (at <= share[k] || k == len.Length - 1) return Math.Min(1f, (s + len[k] * Math.Min(1f, at / share[k])) / total);
                at -= share[k];
                s += len[k];
            }
            return 1f;
        }

        /// <summary>Độ tối của khe giữa 2 lớp vải 0..1: mặt úp vào nhau, càng sâu bên trong càng tối.</summary>
        private static float Shade(float u, int side, Vector3 p)
        {
            const float t = FoldLayer, flat = FoldDepth - 2f * t, a1 = (float)Math.PI * 1.5f * t, a2 = (float)Math.PI * 0.5f * t;
            if (side == 0 && u < (2f * flat + a1 + a2) / (4f * flat + a1 + 2f * a2)) return 0f;   // mặt ngoài chồng khăn
            float inside = Math.Min(Length * 0.5f - Math.Abs(p.X), p.Z + FoldDepth * 0.5f) / 0.02f;
            return Clamp(0.45f + 0.55f * inside);
        }

        private static void Quad(MeshData m, int a, int b, int c, int d)
        {
            // tự xoay chiều tam giác theo pháp tuyến đã đặt
            Vector3 f = Vector3.Cross(m.Pos[b] - m.Pos[a], m.Pos[c] - m.Pos[a]) + Vector3.Cross(m.Pos[c] - m.Pos[a], m.Pos[d] - m.Pos[a]);
            if (Vector3.Dot(f, m.Nrm[a] + m.Nrm[b] + m.Nrm[c] + m.Nrm[d]) >= 0f) m.AddQuad(SceneryMat.Solid, a, b, c, d);
            else m.AddQuad(SceneryMat.Solid, a, d, c, b);
        }

        // ------------------------------------------------------------------ tiện ích

        private static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));

        private static float Saw(float x) => x - (float)Math.Floor(x);

        private static float Step(float a, float b, float x)
        {
            float t = Clamp((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static Vector3 Srgb(string hex)
        {
            int v = Convert.ToInt32(hex.Substring(1), 16);
            return new Vector3((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        }
    }
}
