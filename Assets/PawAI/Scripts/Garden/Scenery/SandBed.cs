using System;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Mặt cát góc vệ sinh (24/12, Dat: "bãi cát chưa giống thật ... làm hiệu ứng bé cào cát lấp lại đi"; C# thuần): cát có khối thật, không còn tấm
    /// phẳng in vệt cào. Lưới độ cao ~2,6 cm: gò thoai thoải, rãnh cào nông vòng quanh cụm đá, mép tản xuống dưới cỏ. Bé cào thì cát lõm xuống,
    /// văng thành gờ phía sau; bé lấp thì hố đầy lại thành ụ; dấu chân lún nhẹ; cào tre kéo qua tới đâu mặt cát phẳng, có rãnh mới tới đó.
    /// Gốc ở giữa bãi, mét, mặt trước nhìn -Z. View (SandView) chép ra Mesh khi <see cref="Version"/> đổi.
    /// </summary>
    public sealed class SandBed
    {
        public const float HalfX = 1.2f, HalfZ = 1.1f, Cell = 0.0265f;

        /// <summary>Khoảng cách 2 rãnh cào, nửa độ sâu rãnh (m).</summary>
        public const float RakeGap = 0.105f, RakeDepth = 0.0105f;

        /// <summary>Cát chỗ sâu nhất bé đào được / ụ cao nhất so với mặt cát (m).</summary>
        public const float MaxDig = 0.1f, MaxPile = 0.09f;

        public const int MaxLumps = 6;

        /// <summary>Cụm đá đứng trong bãi (khớp ZEN trong Tools/Blender/garden_build.py): rãnh cào chạy vòng quanh, bé không cào vào đây.</summary>
        public static readonly Vector2 Stones = new Vector2(-0.44f, 0.40f);

        public readonly int Nx, Nz;
        private readonly float[] _base, _rake, _h, _damp;
        public readonly Vector3[] Pos, Nrm;

        /// <summary>Độ tối từng đỉnh 0..1 (lòng hố, chân gờ, cát ẩm vừa bới lên).</summary>
        public readonly float[] Dark;

        /// <summary>Tăng mỗi lần mặt cát đổi (View so để biết lúc nào phải chép lại lưới).</summary>
        public int Version { get; private set; }

        public SandBed()
        {
            Nx = (int)Math.Round(2f * HalfX / Cell) + 1;
            Nz = (int)Math.Round(2f * HalfZ / Cell) + 1;
            int n = Nx * Nz;
            _base = new float[n];
            _rake = new float[n];
            _h = new float[n];
            _damp = new float[n];
            Pos = new Vector3[n];
            Nrm = new Vector3[n];
            Dark = new float[n];
            for (int j = 0; j < Nz; j++)
                for (int i = 0; i < Nx; i++)
                {
                    int k = j * Nx + i;
                    float x = -HalfX + i * Cell, z = -HalfZ + j * Cell;
                    float inside = Inside(x, z);
                    float dune = Fbm(x * 1.5f + 3f, z * 1.5f + 8f, 2, 211) - 0.5f, lump = Fbm(x * 7f, z * 7f + 4f, 2, 213) - 0.5f;
                    // giữa bãi vun nhẹ, ra mép xuôi xuống rồi chìm dưới mặt đất
                    _base[k] = 0.026f + inside * (0.022f + 0.05f * dune) + 0.012f * lump * inside - 0.34f * (float)Math.Pow(Math.Max(0f, 0.12f - Rim(x, z)), 1.15);
                    _rake[k] = Groove(x, z) * inside;
                    _h[k] = _rake[k];
                    Pos[k] = new Vector3(x, 0f, z);
                }
            Refresh(0, 0, Nx - 1, Nz - 1);
        }

        /// <summary>Bán kính mép bãi theo góc (khớp _sand_rim trong garden_build.py: đá viền đứng đúng mép).</summary>
        public static float RimRadius(float a) =>
            1.02f + 0.045f * (float)Math.Sin(2 * a + 0.6) + 0.03f * (float)Math.Sin(3 * a + 2.1) + 0.018f * (float)Math.Sin(5 * a + 4.0);

        /// <summary>Còn cách mép bao xa (m, âm = ngoài bãi).</summary>
        public static float Rim(float x, float z)
        {
            float q = z / 0.92f;
            return RimRadius((float)Math.Atan2(q, x)) - (float)Math.Sqrt(x * x + q * q);
        }

        /// <summary>0 ở mép, 1 trong lòng bãi.</summary>
        private static float Inside(float x, float z) => Smooth(0.02f, 0.3f, Rim(x, z));

        /// <summary>Rãnh cào: chạy ngang lượn nhẹ, vòng quanh cụm đá; vài chỗ mòn mờ đi cho tự nhiên.</summary>
        private static float Groove(float x, float z)
        {
            float wob = Fbm(x * 2.2f + 5f, z * 2.2f, 2, 121) - 0.5f;
            float dx = x - Stones.X, dz = (z - Stones.Y) * 1.08f, ring = (float)Math.Sqrt(dx * dx + dz * dz) + wob * 0.03f;
            float line = z + 0.05f * (float)Math.Sin(x * 2.7f + 0.7f) + wob * 0.09f;
            float s = Smooth(RakeGap * 4.2f, RakeGap * 5.4f, ring);
            float a = (float)Math.Cos(ring / RakeGap * 2f * Pi), b = (float)Math.Cos(line / RakeGap * 2f * Pi);
            float worn = Smooth(0.3f, 0.55f, Fbm(x * 1.7f + 11f, z * 1.7f, 2, 122));
            return RakeDepth * worn * (a * (1f - s) + b * s);
        }

        public bool Contains(Vector2 p, float margin = 0f) => Rim(p.X, p.Y) > margin;

        /// <summary>Độ cao mặt cát (m, so với gốc bãi) tại điểm trong khung bãi; ngoài lưới = 0.</summary>
        public float Height(Vector2 p)
        {
            int i = (int)Math.Round((p.X + HalfX) / Cell), j = (int)Math.Round((p.Y + HalfZ) / Cell);
            return i < 0 || j < 0 || i >= Nx || j >= Nz ? 0f : Pos[j * Nx + i].Y;
        }

        /// <summary>Cát ở đây cao / thấp hơn mặt cát vừa cào bao nhiêu (m): &lt; 0 = hố, &gt; 0 = ụ.</summary>
        public float Relief(Vector2 p)
        {
            int i = (int)Math.Round((p.X + HalfX) / Cell), j = (int)Math.Round((p.Y + HalfZ) / Cell);
            return i < 0 || j < 0 || i >= Nx || j >= Nz ? 0f : _h[j * Nx + i] - _rake[j * Nx + i];
        }

        /// <summary>Chỗ bé vùi lần thứ k (0..5): bé ra đúng chỗ này, ụ cát mọc lên ở đây (mở lại game vẫn cùng chỗ).</summary>
        public static Vector2 LumpSpot(int k)
        {
            float a = k * 2.3f + 0.4f, r = 0.2f + 0.12f * (k % 3);
            return new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r * 0.85f);
        }

        // ------------------------------------------------------------------ việc làm trên cát

        /// <summary>1 nhát cào: cát lõm ở `at` (kèm vệt móng), văng ra thành gờ phía `throwDir`. `power` 1 = nhát thường.</summary>
        public void Scoop(Vector2 at, Vector2 throwDir, float power = 1f)
        {
            Vector2 d = throwDir.LengthSquared() > 1e-6f ? Vector2.Normalize(throwDir) : new Vector2(0f, -1f), side = new Vector2(-d.Y, d.X);
            const float r = 0.125f;
            Each(at + d * 0.1f, 0.4f, (k, q) =>
            {
                Vector2 o = q - at;
                float u = Vector2.Dot(o, d), v = Vector2.Dot(o, side);
                float hole = (float)Math.Exp(-(u * u / (r * r * 1.7f) + v * v / (r * r)));
                float claw = hole * (0.84f + 0.16f * (float)Math.Cos(v / 0.03f * Pi));   // 3 vệt móng dọc theo hướng cào
                float pu = u - 0.225f, heap = (float)Math.Exp(-(pu * pu / 0.0062f + v * v / 0.016f));
                _h[k] = Clamp(_h[k] + power * (-0.021f * claw + 0.0155f * heap), _rake[k]);
                _damp[k] = Math.Min(1f, _damp[k] + 0.3f * power * (hole + 0.6f * heap));   // cát dưới sâu ẩm, sẫm hơn
            });
        }

        /// <summary>1 nhát lấp: cát quanh `at` lùa vào lòng, hố đầy dần rồi vun thành ụ tròn cao `pile` m.</summary>
        public void Fill(Vector2 at, float pile = 0.035f, float power = 1f)
        {
            Each(at, 0.4f, (k, q) =>
            {
                float d2 = (q - at).LengthSquared(), mid = (float)Math.Exp(-d2 / 0.0165f), d = (float)Math.Sqrt(d2);
                float ring = (float)Math.Exp(-(d - 0.25f) * (d - 0.25f) / 0.0045f);
                float want = pile * mid + 0.002f * (Noise3.Value(new Vector3(q.X, 0f, q.Y) * 31f) - 0.5f) * mid;
                float now = _h[k] - _rake[k] * (1f - mid);
                _h[k] = Clamp(_h[k] + power * (0.34f * (want - now) * mid - 0.0022f * ring * Smooth(0f, 0.02f, _h[k] - _rake[k])), _rake[k]);
                _damp[k] *= 1f - 0.12f * power * mid;
            });
        }

        /// <summary>Dấu chân lún nhẹ, xóa mờ rãnh cào ở chỗ giẫm.</summary>
        public void Press(Vector2 at)
        {
            Each(at, 0.09f, (k, q) =>
            {
                float m = (float)Math.Exp(-(q - at).LengthSquared() / 0.0013f);
                float to = Math.Min(_h[k], -0.009f);   // giẫm đi giẫm lại một chỗ cũng chỉ lún tới đây
                _h[k] = Clamp(_h[k] + (to - _h[k]) * 0.75f * m, _rake[k]);
            });
        }

        /// <summary>Cào tre kéo qua ô x0..x1, z0..z1: cát phẳng lại, rãnh mới hiện ra, hết vệt ẩm.</summary>
        public void Rake(float x0, float x1, float z0 = -HalfZ, float z1 = HalfZ)
        {
            int a = Math.Max(0, (int)Math.Floor((Math.Min(x0, x1) + HalfX) / Cell)), b = Math.Min(Nx - 1, (int)Math.Ceiling((Math.Max(x0, x1) + HalfX) / Cell));
            int c = Math.Max(0, (int)Math.Floor((z0 + HalfZ) / Cell)), d = Math.Min(Nz - 1, (int)Math.Ceiling((z1 + HalfZ) / Cell));
            if (b < a || d < c) return;
            for (int j = c; j <= d; j++)
                for (int i = a; i <= b; i++)
                {
                    int k = j * Nx + i;
                    _h[k] = _rake[k];
                    _damp[k] = 0f;
                }
            Refresh(a, c, b, d);
        }

        /// <summary>
        /// Gió + hạt cát tự trôi: dấu chân, vệt cào của bé mờ dần về mặt cát phẳng (mỗi lần `k` phần), trừ `lumps` ụ bé đã vùi. false = đã phẳng, khỏi vẽ lại.
        /// </summary>
        public bool Settle(float k, int lumps)
        {
            bool moved = false;
            for (int n = 0; n < _h.Length; n++)
            {
                float off = _rake[n] - _h[n];
                if (Math.Abs(off) < 0.0004f && _damp[n] < 0.02f) continue;
                var q = new Vector2(Pos[n].X, Pos[n].Z);
                bool keep = false;
                for (int l = 0; l < Math.Min(lumps, MaxLumps) && !keep; l++) keep = (q - LumpSpot(l)).LengthSquared() < 0.05f;
                if (keep) continue;
                _h[n] += off * k;
                _damp[n] *= 1f - k;
                moved = true;
            }
            if (moved) Refresh(0, 0, Nx - 1, Nz - 1);
            return moved;
        }

        /// <summary>Đặt mặt cát đúng với số lần bẩn (mở lại game): cát cào sẵn + `lumps` ụ bé đã vùi.</summary>
        public void Reset(int lumps)
        {
            Rake(-HalfX, HalfX);
            for (int k = 0; k < Math.Min(lumps, MaxLumps); k++)
            {
                Vector2 at = LumpSpot(k);
                Scoop(at, new Vector2(0f, -1f), 0.6f);
                for (int i = 0; i < 9; i++) Fill(at);
            }
        }

        // ------------------------------------------------------------------ lưới

        private static float Clamp(float h, float rest) => Math.Max(rest - MaxDig, Math.Min(rest + MaxPile, h));

        /// <summary>Gọi `f` cho mọi ô trong lòng bãi cách `at` dưới `r`, rồi tính lại phần lưới đó.</summary>
        private void Each(Vector2 at, float r, Action<int, Vector2> f)
        {
            int i0 = Math.Max(1, (int)((at.X - r + HalfX) / Cell)), i1 = Math.Min(Nx - 2, (int)((at.X + r + HalfX) / Cell) + 1);
            int j0 = Math.Max(1, (int)((at.Y - r + HalfZ) / Cell)), j1 = Math.Min(Nz - 2, (int)((at.Y + r + HalfZ) / Cell) + 1);
            if (i1 < i0 || j1 < j0) return;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = j * Nx + i;
                    var q = new Vector2(Pos[k].X, Pos[k].Z);
                    if ((q - at).LengthSquared() > r * r || Rim(q.X, q.Y) < 0.05f) continue;
                    f(k, q);
                }
            Refresh(i0, j0, i1, j1);
        }

        private void Refresh(int i0, int j0, int i1, int j1)
        {
            i0 = Math.Max(0, i0 - 1);
            j0 = Math.Max(0, j0 - 1);
            i1 = Math.Min(Nx - 1, i1 + 1);
            j1 = Math.Min(Nz - 1, j1 + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = j * Nx + i;
                    Pos[k].Y = _base[k] + _h[k];
                }
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    int k = j * Nx + i, l = i > 0 ? k - 1 : k, r = i < Nx - 1 ? k + 1 : k, d = j > 0 ? k - Nx : k, u = j < Nz - 1 ? k + Nx : k;
                    float y = Pos[k].Y, sx = (Pos[r].Y - Pos[l].Y) / (Pos[r].X - Pos[l].X), sz = (Pos[u].Y - Pos[d].Y) / (Pos[u].Z - Pos[d].Z);
                    Nrm[k] = Vector3.Normalize(new Vector3(-sx, 1f, -sz));
                    float low = (Pos[l].Y + Pos[r].Y + Pos[d].Y + Pos[u].Y) * 0.25f - y;   // trũng hơn xung quanh thì tối
                    float hole = Math.Max(0f, _rake[k] - _h[k]);
                    Dark[k] = Clamp01(0.05f + low * 26f + hole * 3.6f + 0.3f * _damp[k]);
                }
            Version++;
        }

        /// <summary>Tam giác của lưới (bỏ phần chìm hẳn dưới đất ngoài mép).</summary>
        public int[] Triangles()
        {
            var t = new System.Collections.Generic.List<int>();
            for (int j = 0; j < Nz - 1; j++)
                for (int i = 0; i < Nx - 1; i++)
                {
                    int a = j * Nx + i, b = a + 1, c = a + Nx, d = c + 1;
                    if (Rim(Pos[a].X + Cell * 0.5f, Pos[a].Z + Cell * 0.5f) < -0.1f) continue;
                    t.Add(a);
                    t.Add(c);
                    t.Add(d);
                    t.Add(a);
                    t.Add(d);
                    t.Add(b);
                }
            return t.ToArray();
        }
    }
}
