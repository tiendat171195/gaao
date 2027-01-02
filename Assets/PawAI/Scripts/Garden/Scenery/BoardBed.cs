using System;
using System.Numerics;
using PawAI.Pet;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// G113 · Mặt đất của bàn cờ ca-rô (C# thuần, test được): khoảng cỏ bị cào trơ ra đất nâu, các nét kẻ / X / O là rãnh móng lõm thật,
    /// đất dồn lên 2 bên mép rãnh. Gốc ở tâm bàn, mét. Lưới bám theo mặt vườn, mép tan dần vào cỏ (cùng màu cỏ với mặt đất quanh đó).
    /// View (BoardView) chép ra Mesh mỗi khi bàn cờ đổi.
    /// </summary>
    public sealed class BoardBed
    {
        /// <summary>Số đỉnh mỗi chiều; đất thò ra ngoài 9 ô bao xa (m), lưới thò thêm bao xa.</summary>
        public const int N = 113;
        public const float Apron = 0.17f, Skirt = 0.17f;

        /// <summary>Nửa bề rộng nét (theo cạnh ô), độ sâu rãnh, gờ đất 2 bên (m).</summary>
        public const float LineWidth = 0.042f, MarkWidth = 0.055f, StrikeWidth = 0.066f, Depth = 0.015f, Ridge = 0.008f;

        /// <summary>Đất tơi cao hơn mặt cỏ cũ bao nhiêu (m): đáy rãnh vẫn phải nằm trên mặt vườn, không thì lòng rãnh lòi màu cỏ.</summary>
        public const float Rise = 0.021f;

        private const int Coarse = 17, Cells = TicTacToe.Size, LineKeys = 4, StrikeKey = LineKeys + Cells;
        private const float Far = 9f;

        private readonly MeetBoard _b;
        private readonly float[] _ground, _edge, _patch, _grain, _shakeX, _shakeZ;
        private readonly Vector4[] _grass;
        private readonly Vector2[] _under;

        /// <summary>Cách nét gần nhất bao nhiêu lần nửa bề rộng: 4 đường kẻ / dấu X O + nét gạch (xóa được).</summary>
        private readonly float[] _line, _mark;
        private readonly float[] _done = new float[StrikeKey + 1];
        private readonly int[] _was = new int[Cells];
        private int _wasStrike = -1;

        public readonly float Size, Step, HalfSoil;
        public readonly Vector3[] Pos, Nrm;

        /// <summary>rgb = màu cỏ, w = độ tối; x = phần đất trơ 0..1; giọng đất −1 ẩm .. +1 khô.</summary>
        public readonly Vector4[] Col;
        public readonly float[] Dirt, Tone;

        /// <summary>Bản bàn cờ đang vẽ (-1 = chưa).</summary>
        public int Shown { get; private set; } = -1;

        public MeetBoard Board => _b;

        /// <summary>`origin` = độ cao gốc lưới (m, thế giới).</summary>
        public float Origin { get; }

        public BoardBed(MeetBoard b, GardenTerrain t)
        {
            _b = b ?? throw new ArgumentNullException(nameof(b));
            HalfSoil = b.Half + Apron;
            Size = 2f * (HalfSoil + Skirt);
            Step = Size / (N - 1);
            int n = N * N;
            _ground = new float[n];
            _edge = new float[n];
            _patch = new float[n];
            _grain = new float[n];
            _shakeX = new float[n];
            _shakeZ = new float[n];
            _grass = new Vector4[n];
            _under = new Vector2[n];
            _line = new float[n];
            _mark = new float[n];
            Pos = new Vector3[n];
            Nrm = new Vector3[n];
            Col = new Vector4[n];
            Dirt = new float[n];
            Tone = new float[n];
            Origin = t != null ? t.HeightAt(b.Center) : 0f;
            Lay(t);
            Clear(_line);
            Clear(_mark);
        }

        /// <summary>Lấy độ cao + màu cỏ của vườn ở lưới thưa rồi nội suy (lưới mặt đất thật cũng thưa cỡ đó), rồi nhiễu riêng từng đỉnh.</summary>
        private void Lay(GardenTerrain t)
        {
            var h = new float[Coarse * Coarse];
            var c = new Vector4[h.Length];
            var u = new Vector2[h.Length];
            for (int j = 0; j < Coarse; j++)
                for (int i = 0; i < Coarse; i++)
                {
                    int k = j * Coarse + i;
                    float x = _b.Center.X + (i / (Coarse - 1f) - 0.5f) * Size, z = _b.Center.Y + (j / (Coarse - 1f) - 0.5f) * Size;
                    if (t == null)
                    {
                        c[k] = TerrainMesher.Lawn;
                        u[k] = new Vector2(0f, 0.5f);
                        continue;
                    }
                    float y = t.HeightAt(new Vector2(x, z));
                    h[k] = y - Origin;
                    TerrainMesher.Shade(t, x, z, y, out c[k], out Vector2 uv, out Vector4 extra);
                    u[k] = new Vector2(uv.X, extra.W);
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int k = j * N + i;
                    float x = -Size * 0.5f + i * Step, z = -Size * 0.5f + j * Step;
                    float a = i / (N - 1f) * (Coarse - 1), b = j / (N - 1f) * (Coarse - 1);
                    int ia = Math.Min(Coarse - 2, (int)a), jb = Math.Min(Coarse - 2, (int)b), q = jb * Coarse + ia;
                    a -= ia;
                    b -= jb;
                    _ground[k] = Lerp(Lerp(h[q], h[q + 1], a), Lerp(h[q + Coarse], h[q + Coarse + 1], a), b);
                    _grass[k] = Vector4.Lerp(Vector4.Lerp(c[q], c[q + 1], a), Vector4.Lerp(c[q + Coarse], c[q + Coarse + 1], a), b);
                    _under[k] = Vector2.Lerp(Vector2.Lerp(u[q], u[q + 1], a), Vector2.Lerp(u[q + Coarse], u[q + Coarse + 1], a), b);
                    Pos[k] = new Vector3(x, _ground[k], z);
                    float wob = Fbm(x * 2.6f + 9f, z * 2.6f + 4f, 3, 311);
                    _patch[k] = Fbm(x * 3.4f + 2f, z * 3.4f, 2, 313);
                    _grain[k] = Fbm(x * 15f, z * 15f + 7f, 2, 317) - 0.5f;
                    _edge[k] = HalfSoil - Rounded(x, z, HalfSoil) + 0.2f * (wob - 0.5f) + 0.07f * _grain[k];   // mép lởm chởm theo từng túm cỏ
                    _shakeX[k] = (Fbm(x * 4.1f, z * 4.1f + 3f, 2, 319) - 0.5f) * 0.045f;
                    _shakeZ[k] = (Fbm(x * 4.1f + 21f, z * 4.1f, 2, 321) - 0.5f) * 0.045f;
                }
        }

        /// <summary>"Bán kính" của điểm trong ô vuông bo góc nửa cạnh `half`: bằng `half` ở mép.</summary>
        private static float Rounded(float x, float z, float half)
        {
            float r = half * 0.45f, qx = Math.Abs(x) - (half - r), qz = Math.Abs(z) - (half - r);
            float ox = Math.Max(0f, qx), oz = Math.Max(0f, qz);
            return half - r + (float)Math.Sqrt(ox * ox + oz * oz) + Math.Min(0f, Math.Max(qx, qz));
        }

        private static void Clear(float[] a)
        {
            for (int i = 0; i < a.Length; i++) a[i] = Far;
        }

        // ------------------------------------------------------------------ vẽ theo bàn cờ

        /// <summary>Cập nhật lưới theo bàn cờ. false = không có gì đổi.</summary>
        public bool Refresh()
        {
            if (Shown == _b.Version) return false;
            Shown = _b.Version;
            for (int k = 0; k < 4; k++)
            {
                if (_b.Lines[k] <= _done[k]) continue;
                _b.LineEnds(k, out Vector2 a, out Vector2 z);
                Segment(_line, a - _b.Center, z - _b.Center, _done[k], _b.Lines[k], LineWidth * _b.Cell);
                _done[k] = _b.Lines[k];
            }
            bool wiped = _wasStrike >= 0 && _b.Strike != _wasStrike;
            for (int i = 0; i < Cells && !wiped; i++) wiped = _was[i] != 0 && _b.Marks[i] != _was[i];
            if (wiped)
            {
                Clear(_mark);
                for (int i = LineKeys; i < _done.Length; i++) _done[i] = 0f;
            }
            for (int i = 0; i < Cells; i++)
            {
                _was[i] = _b.Marks[i];
                int key = LineKeys + i;
                if (_b.Marks[i] == 0 || _b.Drawn[i] <= _done[key]) continue;
                Mark(_b.CellAt(i) - _b.Center, _b.Marks[i], i, _done[key], _b.Drawn[i]);
                _done[key] = _b.Drawn[i];
            }
            _wasStrike = _b.Strike;
            if (_b.StrikeAt > _done[StrikeKey] && _b.StrikeEnds(out Vector2 from, out Vector2 to))
            {
                Segment(_mark, from - _b.Center, to - _b.Center, _done[StrikeKey], _b.StrikeAt, StrikeWidth * _b.Cell);
                _done[StrikeKey] = _b.StrikeAt;
            }
            Shape();
            return true;
        }

        /// <summary>X = 2 nét chéo, O = 1 vòng; nghiêng lệch mỗi ô một chút như vẽ tay.</summary>
        private void Mark(Vector2 at, int who, int cell, float from, float to)
        {
            float tilt = ((cell * 37 + who * 11) % 10 / 9f - 0.5f) * 0.3f, r = _b.Cell * 0.29f, w = MarkWidth * _b.Cell;
            if (who == 1)
            {
                Vector2 Turn(float x, float z) => at + new Vector2(x * (float)Math.Cos(tilt) - z * (float)Math.Sin(tilt), x * (float)Math.Sin(tilt) + z * (float)Math.Cos(tilt)) * r;
                if (from < 0.5f) Segment(_mark, Turn(-1f, 1f), Turn(1f, -1f), from * 2f, Math.Min(1f, to * 2f), w);
                if (to > 0.5f) Segment(_mark, Turn(1f, 1f), Turn(-1f, -1f), Math.Max(0f, from * 2f - 1f), to * 2f - 1f, w);
                return;
            }
            r *= 1.06f;
            float top = 0.25f + tilt * 0.3f, end = to * 1.02f;   // bắt đầu từ trên đỉnh, vòng ngược kim đồng hồ
            Each(at, r + w * 4f, (k, p) =>
            {
                Vector2 d = p - at;
                float a = ((float)Math.Atan2(d.Y, d.X) / (2f * Pi) + 2f - top) % 1f;
                if (a < end || to >= 1f)
                {
                    Put(_mark, k, Math.Abs(d.Length() - r), w);
                    return;
                }
                float ang = (end + top) * 2f * Pi;
                Put(_mark, k, (p - at - new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * r).Length(), w);
            });
        }

        private void Segment(float[] into, Vector2 a, Vector2 b, float from, float to, float w)
        {
            Vector2 d = b - a, p0 = a + d * Math.Max(0f, from - 0.02f), p1 = a + d * to;
            float len2 = Math.Max(1e-6f, d.LengthSquared());
            Vector2 mid = (p0 + p1) * 0.5f, half = new Vector2(Math.Abs(p1.X - p0.X), Math.Abs(p1.Y - p0.Y)) * 0.5f;
            Each(mid, half + new Vector2(w * 4f), (k, p) =>
            {
                float t = Math.Max(0f, Math.Min(to, Vector2.Dot(p - a, d) / len2));
                float thin = 0.72f + 0.28f * Smooth(0f, 0.1f, Math.Min(t, 1f - t));   // 2 đầu nét thon lại
                Put(into, k, (p - a - d * t).Length(), w * thin);
            });
        }

        private static void Put(float[] into, int k, float dist, float w)
        {
            float r = dist / w;
            if (r < into[k]) into[k] = r;
        }

        private void Each(Vector2 at, float r, Action<int, Vector2> f) => Each(at, new Vector2(r), f);

        private void Each(Vector2 at, Vector2 r, Action<int, Vector2> f)
        {
            int i0 = Math.Max(0, (int)((at.X - r.X - 0.03f) / Step + N * 0.5f) - 1), i1 = Math.Min(N - 1, (int)((at.X + r.X + 0.03f) / Step + N * 0.5f) + 1);
            int j0 = Math.Max(0, (int)((at.Y - r.Y - 0.03f) / Step + N * 0.5f) - 1), j1 = Math.Min(N - 1, (int)((at.Y + r.Y + 0.03f) / Step + N * 0.5f) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = j * N + i;
                    f(k, new Vector2(Pos[k].X + _shakeX[k], Pos[k].Z + _shakeZ[k]));   // nét hơi run
                }
        }

        private static void Profile(float r, out float groove, out float ridge)
        {
            groove = ridge = 0f;
            if (r >= 3.6f) return;
            groove = (float)Math.Exp(-r * r * r * r * 0.9f);
            float e = (r - 1.75f) / 0.6f;
            ridge = (float)Math.Exp(-e * e);
        }

        /// <summary>Từ khoảng cách tới nét → độ cao, màu, pháp tuyến.</summary>
        private void Shape()
        {
            float clear = Clamp01(_b.Clear), ink = Clamp01(_b.Ink);
            for (int k = 0; k < Pos.Length; k++)
            {
                float shown = clear >= 1f ? 1f : Clamp01((clear * 1.7f - _patch[k] * 0.9f) * 2.2f);   // cỏ tróc ra / mọc lại từng mảng
                float soil = shown * Smooth(-0.02f, 0.13f, _edge[k]);
                float lift = -0.02f + 0.024f * Smooth(0f, 0.2f, soil) + (Rise - 0.004f) * Smooth(0.15f, 1f, soil), g = 0f, rim = 0f;
                if (soil > 0.01f)
                {
                    Profile(_line[k], out g, out rim);
                    Profile(_mark[k], out float gm, out float rm);
                    g = Math.Max(g, gm * ink);
                    rim = Math.Max(rim, rm * ink) * (1f - g);
                    // mép ngoài: đất + rễ cỏ bị hất ra thành gờ lổn nhổn
                    float heap = Smooth(0f, 0.07f, _edge[k]) * Smooth(0.2f, 0.09f, _edge[k]);
                    lift += soil * (-Depth * g + Ridge * rim * (0.7f + 1.3f * (_grain[k] + 0.5f)) + 0.016f * heap * (_grain[k] + 0.55f) + 0.005f * _grain[k] * (1f - g));
                }
                Pos[k].Y = _ground[k] + lift;
                Dirt[k] = Math.Max(_under[k].X, soil);
                Tone[k] = 0.14f + 0.34f * _grain[k] - 0.95f * g + 0.2f * rim;   // mặt đất khô sáng, lòng rãnh ẩm sẫm
                Col[k] = new Vector4(_grass[k].X, _grass[k].Y, _grass[k].Z, 1f - (1f - _grass[k].W) * (1f - 0.55f * g * soil) * (1f - 0.1f * (1f - shown)));
            }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int k = j * N + i, l = i > 0 ? k - 1 : k, r = i < N - 1 ? k + 1 : k, d = j > 0 ? k - N : k, u = j < N - 1 ? k + N : k;
                    float sx = (Pos[r].Y - Pos[l].Y) / (Pos[r].X - Pos[l].X), sz = (Pos[u].Y - Pos[d].Y) / (Pos[u].Z - Pos[d].Z);
                    Nrm[k] = Vector3.Normalize(new Vector3(-sx, 1f, -sz));
                }
        }

        /// <summary>Bé đứng ở `p` (khung bàn cờ) thì chân cao hơn mặt vườn bao nhiêu (m): đúng mặt đất tơi, không tính rãnh.</summary>
        public float Stand(Vector2 p)
        {
            float s = Smooth(-0.02f, 0.13f, HalfSoil - Rounded(p.X, p.Y, HalfSoil)) * Clamp01(_b.Clear * 1.4f - 0.2f);
            return Rise * s;
        }

        /// <summary>Mảng lớn 0..1 của mặt đất (kênh cuối UV1).</summary>
        public float Broad(int k) => _under[k].Y;

        /// <summary>Độ cao mặt đất bàn cờ so với mặt vườn ở điểm `p` (khung bàn cờ): âm = trong rãnh.</summary>
        public float Relief(Vector2 p)
        {
            int i = (int)Math.Round((p.X + Size * 0.5f) / Step), j = (int)Math.Round((p.Y + Size * 0.5f) / Step);
            if (i < 0 || j < 0 || i >= N || j >= N) return 0f;
            return Pos[j * N + i].Y - _ground[j * N + i];
        }

        public int[] Triangles()
        {
            var t = new int[(N - 1) * (N - 1) * 6];
            int n = 0;
            for (int j = 0; j < N - 1; j++)
                for (int i = 0; i < N - 1; i++)
                {
                    int a = j * N + i, b = a + 1, c = a + N, d = c + 1;
                    t[n++] = a;
                    t[n++] = c;
                    t[n++] = d;
                    t[n++] = a;
                    t[n++] = d;
                    t[n++] = b;
                }
            return t;
        }
    }
}
