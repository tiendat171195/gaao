using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Vải khăn thật (26/12, Dat: "làm lại model khăn lau, đang không thật"): lưới hạt nối nhau bằng lò xo, rơi xuống và vắt lên thân bé (<see cref="BodyShell"/>),
    /// chỗ bàn tay ấn thì ôm sát da và đi theo tay, phần còn lại bị kéo theo, dồn nếp, đung đưa 2 bên hông. Tọa độ của bé (mét). C# thuần, không rác bộ nhớ khi chạy.
    /// U = ngang qua lưng (bề dài khăn), V = dọc sống lưng.
    /// </summary>
    public sealed class TowelCloth
    {
        public const int Nu = 29, Nv = 17, Count = Nu * Nv;

        private const float Step = 1f / 180f;
        private const int MaxSteps = 8;

        private struct Link
        {
            public int A, B;
            public float Rest, Soft;   // Soft = độ mềm (0 = cứng)
        }

        public readonly Vector3[] Pos = new Vector3[Count];
        private readonly Vector3[] _old = new Vector3[Count];
        private readonly float[] _grip = new float[Count];
        private readonly Link[] _links;
        private readonly int _threads;

        /// <summary>Khổ khăn (m): ngang lưng × dọc lưng.</summary>
        public float Width { get; private set; }
        public float Length { get; private set; }

        /// <summary>Khăn cách da bấy nhiêu (bề dày khăn + lớp lông bên dưới).</summary>
        public float Offset = 0.014f;

        /// <summary>Chỗ tay ấn: dọc lưng (z), góc quanh thân (rad, 0 = đỉnh lưng), khăn xoay theo tay (rad).</summary>
        public float HandZ, HandAngle, Twist;

        /// <summary>Tay nắm khăn lệch khỏi giữa khăn bấy nhiêu mét theo chiều dọc lưng (khăn trùm: tay chà chỗ nào thì ấn chỗ đó, cả tấm khăn chỉ xê dịch ít).</summary>
        public float GripZ;
        private float _gripAt;

        /// <summary>Khăn trùm: hàng giữa (dọc sống lưng) luôn được giữ nhẹ từ mông tới gáy, không tuột xuống lúc bé ngồi dốc lưng.</summary>
        public float Spine;
        /// <summary>Khăn trùm: 2 góc trước kéo ra trước bấy nhiêu mét, ôm vòng qua vai xuống ngực như choàng khăn (giữa mép trước vẫn dừng ở gáy).</summary>
        public float Shawl;
        private readonly float[] _rowZ = new float[Nv];   // từng hàng khăn nằm ở lát nào của thân

        /// <summary>1 = tay ấn khăn lên người bé, 0 = buông.</summary>
        public float Press = 1f;

        /// <summary>Nhấc khăn khỏi lưng bấy nhiêu mét (lúc hiện ra / cất đi).</summary>
        public float Lift;

        /// <summary>Đang nhấc khăn từ chỗ khác tới lưng bé: 0 = còn ở `CarryFrom`, 1 = đã tới.</summary>
        public float Carry = 1f;
        public Vector3 CarryFrom;

        /// <summary>Mặt đất phẳng (m, tọa độ của bé). Chăn để rất thấp: nền dốc đã nằm trong <see cref="LieShell"/>.</summary>
        public float FloorY;

        /// <summary>Độ níu khi trượt trên người bé 0..1 (khăn chà thì trơn, chăn bông thì nằm yên).</summary>
        public float Rough = 0.3f;

        /// <summary>Kéo nhẹ từng hạt về chỗ (x, z) này, 0 = thả tự do (chăn theo bé trở mình).</summary>
        public readonly Vector2[] Guide = new Vector2[Count];
        public float GuideK;

        private float _time;

        public TowelCloth()
        {
            int n = 0;
            for (int pass = 0; pass < 2; pass++)   // lượt 1 đếm, lượt 2 ghi
            {
                n = 0;
                for (int kind = 0; kind < 2; kind++)   // sợi ngang, sợi dọc đứng trước (giải 2 lần mỗi bước cho vải khỏi giãn)
                {
                    for (int i = 0; i < Nu; i++)
                    for (int k = 0; k < Nv; k++)
                    {
                        if (kind == 0)
                        {
                            Put(i, k, i + 1, k, 0f, pass, ref n);
                            Put(i, k, i, k + 1, 0f, pass, ref n);
                            continue;
                        }
                        Put(i, k, i + 1, k + 1, 0.35f, pass, ref n);
                        Put(i, k, i + 1, k - 1, 0.35f, pass, ref n);
                        Put(i, k, i + 2, k, 1f, pass, ref n);
                        Put(i, k, i, k + 2, 1f, pass, ref n);
                    }
                    if (kind == 0) _threads = n;
                }
                if (pass == 0) _links = new Link[n];
            }
        }

        private void Put(int i, int k, int i2, int k2, float soft, int pass, ref int n)
        {
            if (i2 >= Nu || k2 >= Nv || k2 < 0) return;
            if (pass == 1) _links[n] = new Link { A = At(i, k), B = At(i2, k2), Soft = soft };
            n++;
        }

        public static int At(int i, int k) => i * Nv + k;

        /// <summary>Đặt khổ khăn. Mép khăn dài hơn chút (vải dệt thật mép hơi nhăn sóng).</summary>
        public void Resize(float width, float length)
        {
            Width = width;
            Length = length;
            float du = width / (Nu - 1), dv = length / (Nv - 1);
            for (int e = 0; e < _links.Length; e++)
            {
                int a = _links[e].A, b = _links[e].B, i = a / Nv, k = a % Nv, di = b / Nv - i, dk = b % Nv - k;
                float rim = Math.Max(Math.Abs((i + di * 0.5f) / (Nu - 1f) - 0.5f), Math.Abs((k + dk * 0.5f) / (Nv - 1f) - 0.5f)) * 2f;
                float loose = 1f + 0.045f * Smooth(0.75f, 1f, rim);
                _links[e].Rest = (float)Math.Sqrt(di * di * du * du + dk * dk * dv * dv) * loose;
            }
            Grip();
        }

        private void Grip()
        {
            _gripAt = GripZ;
            float width = Width, length = Length, g = 0.2f * width;
            for (int i = 0; i < Nu; i++)
            for (int k = 0; k < Nv; k++)
            {
                float x = (i / (Nu - 1f) - 0.5f) * width, z = (k / (Nv - 1f) - 0.5f) * length - GripZ;
                _grip[At(i, k)] = 1f - Smooth(0.45f, 1f, (float)Math.Sqrt(x * x + z * z * 1.4f) / g);
            }
        }

        /// <summary>Khăn trải phẳng ngay trên lưng (sắp rơi xuống).</summary>
        public void StartAbove(BodyShell body, float height)
        {
            Vector3 c = body.Point(HandZ, HandAngle * 0.5f, Offset + height);
            for (int i = 0; i < Nu; i++)
            for (int k = 0; k < Nv; k++)
            {
                float u = i / (Nu - 1f) - 0.5f, v = k / (Nv - 1f) - 0.5f;
                // khăn đang cầm giữa: 2 đầu rủ xuống sẵn, mặt gợn
                float y = -0.9f * Width * u * u + 0.012f * Width * (float)Math.Sin(v * 11f + u * 4f);
                Pos[At(i, k)] = c + new Vector3(u * Width * 0.9f, y, v * Length - GripZ);
            }
            Rest();
        }

        /// <summary>Bắt đầu từ hình có sẵn (khăn đang gấp trên cỏ): `at` nhận (u, v) 0..1, trả về điểm theo tọa độ của bé.</summary>
        public void StartFrom(Func<float, float, Vector3> at)
        {
            for (int i = 0; i < Nu; i++)
            for (int k = 0; k < Nv; k++) Pos[At(i, k)] = at(i / (Nu - 1f), k / (Nv - 1f));
            Rest();
        }

        private void Rest()
        {
            Array.Copy(Pos, _old, Count);
            _time = 0f;
        }

        public void Update(float dt, BodyShell body) => Update(dt, body, body);

        /// <summary>Vải nằm lên 1 vật bất kỳ, không có tay giữ (chăn).</summary>
        public void Update(float dt, IClothBody solid) => Update(dt, null, solid);

        /// <summary>`held` = thân để tay ấn khăn lên, `solid` = bề mặt vải thật sự nằm trên (bé đắp chăn: mặt chăn).</summary>
        public void Update(float dt, BodyShell held, IClothBody solid)
        {
            if (Math.Abs(GripZ - _gripAt) > 1e-4f) Grip();
            if (held != null)
                for (int k = 0; k < Nv; k++)
                {
                    float z = (k / (Nv - 1f) - 0.5f) * Length - GripZ;
                    _rowZ[k] = Spine > 0f ? held.Along(HandZ, z) - HandZ : z;
                }
            _time = Math.Min(_time + Math.Max(0f, dt), Step * MaxSteps);
            while (_time >= Step)
            {
                _time -= Step;
                Tick(held, solid);
            }
        }

        private void Tick(BodyShell held, IClothBody body)
        {
            const float gravity = 9.8f * Step * Step, drag = 0.978f;
            float cap = 0.02f * Math.Max(0.5f, Width);   // không hạt nào lao quá nhanh trong 1 bước
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = Pos[i], v = (p - _old[i]) * drag;
                float m = v.Length();
                if (m > cap) v *= cap / m;
                _old[i] = p;
                p += v;
                p.Y -= gravity;
                Pos[i] = p;
            }
            if (held != null) Hold(held);
            if (GuideK > 0f)
                for (int i = 0; i < Count; i++)
                {
                    Vector3 pull = new Vector3(Guide[i].X - Pos[i].X, 0f, Guide[i].Y - Pos[i].Z) * (GuideK * (0.15f + 0.85f * _grip[i]));
                    Pos[i] += pull;
                    _old[i] += pull * 0.7f;
                }
            Pull(_threads, _links.Length);
            Pull(0, _threads);
            if (Carry >= 1f) Apart();   // đang bung ra giữa không trung thì các lớp gấp phải tách tự do
            Pull(0, _threads);
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = Pos[i];
                if (body.PushOut(ref p, Offset, out Vector3 n))
                {
                    // lông níu khăn: trượt trên da bị ghì lại
                    Vector3 s = p - _old[i];
                    Vector3 t = s - n * Vector3.Dot(s, n);
                    _old[i] += t * Rough;
                }
                if (p.Y < FloorY + Offset)
                {
                    p.Y = FloorY + Offset;
                    _old[i] += (p - _old[i]) * 0.5f;
                }
                Pos[i] = p;
            }
        }

        private void Pull(int from, int to)
        {
            for (int e = from; e < to; e++)
            {
                ref Link l = ref _links[e];
                Vector3 d = Pos[l.B] - Pos[l.A];
                float len = d.Length();
                if (len < 1e-6f) continue;
                float diff = (len - l.Rest) / len;
                if (l.Soft > 0f) diff *= l.Soft >= 1f ? (diff < 0f ? 0.34f : 0.03f) : 0.35f;   // gập lại thì vải dày cưỡng lại, duỗi thẳng thì không
                d *= diff * 0.5f;
                Pos[l.A] += d;
                Pos[l.B] -= d;
            }
        }

        private const int Table = 1024;
        private readonly int[] _head = new int[Table], _next = new int[Count];

        private static int Cell(int x, int y, int z) => unchecked((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & (Table - 1);

        /// <summary>2 lớp khăn chồng lên nhau không xuyên qua nhau: các hạt không kề nhau giữ khoảng cách tối thiểu (tìm hàng xóm bằng bảng băm ô).</summary>
        private void Apart()
        {
            float gap = 0.86f * Math.Max(Width / (Nu - 1), Length / (Nv - 1)), inv = 1f / gap, gap2 = gap * gap;
            for (int h = 0; h < Table; h++) _head[h] = -1;
            for (int a = 0; a < Count; a++)
            {
                Vector3 p = Pos[a];
                int x = (int)Math.Floor(p.X * inv), y = (int)Math.Floor(p.Y * inv), z = (int)Math.Floor(p.Z * inv), i = a / Nv, k = a % Nv;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                for (int dz = -1; dz <= 1; dz++)
                    for (int b = _head[Cell(x + dx, y + dy, z + dz)]; b >= 0; b = _next[b])
                    {
                        Vector3 d = Pos[a] - Pos[b];
                        float l2 = d.LengthSquared();
                        if (l2 >= gap2 || l2 < 1e-12f || Math.Abs(i - b / Nv) <= 1 && Math.Abs(k - b % Nv) <= 1) continue;
                        float l = (float)Math.Sqrt(l2);
                        d *= (gap - l) / l * 0.4f;
                        Pos[a] += d;
                        Pos[b] -= d;
                        // áp vào nhau thì níu nhau: không trượt như giấy bóng
                        Vector3 va = Pos[a] - _old[a], vb = Pos[b] - _old[b], m = (va - vb) * 0.08f;
                        _old[a] += m;
                        _old[b] -= m;
                    }
                int c = Cell(x, y, z);
                _next[a] = _head[c];
                _head[c] = a;
            }
        }

        /// <summary>Phần khăn dưới lòng bàn tay: kéo về đúng chỗ trên da quanh tay (ôm theo thân), càng xa tay càng thả tự do.</summary>
        private void Hold(BodyShell body)
        {
            if (Press <= 0f && Lift <= 0f) return;
            float r = Math.Max(0.03f, body.Radius(HandZ, HandAngle) + Offset), c = (float)Math.Cos(Twist), s = (float)Math.Sin(Twist);
            // đường nhấc khăn: từ trên cỏ vồng lên cao rồi hạ xuống lưng; trên đường đi khăn trải phẳng, gần tới mới ôm theo thân
            float far = 1f - Smooth(0f, 1f, Carry), flat = 1f - Smooth(0.6f, 1f, Carry);
            Vector3 land = body.Point(HandZ, HandAngle, Offset), air = Vector3.Lerp(land, CarryFrom, far) + new Vector3(0f, 4f * far * (1f - far) * 0.42f * Width, 0f);
            float open = Carry < 1f ? 0.6f * Smooth(0.05f, 0.35f, Carry) : 0f;   // giũ khăn: cả tấm mở ra trên đường tới lưng, đáp xuống ngay ngắn
            float hold = Math.Max(Press, Math.Min(1f, Lift * 20f));
            for (int i = 0; i < Nu; i++)
            for (int k = 0; k < Nv; k++)
            {
                int a = At(i, k);
                float side = Math.Abs(i / (Nu - 1f) - 0.5f) * 2f;   // 0 = sống lưng .. 1 = mép khăn
                float front = Shawl > 0f ? Smooth(0.45f, 1f, k / (Nv - 1f)) * Smooth(0.1f, 0.45f, side) : 0f, wrap = front * (1f - Smooth(0.6f, 0.85f, side));
                float w = Math.Max(Math.Max(_grip[a], open), Math.Max(Spine * (1f - Smooth(0.12f, 0.4f, side)), 0.35f * wrap)) * hold;
                if (w <= 0f) continue;
                float x = (i / (Nu - 1f) - 0.5f) * Width, z = _rowZ[k] + Shawl * front;
                float x2 = x * c + z * s, z2 = z * c - x * s;
                Vector3 to = body.Point(HandZ + z2, HandAngle + x2 / r, Offset);
                if (Carry < 1f) to = air + Vector3.Lerp(to - land, new Vector3(x2 * 0.94f, -x2 * x2 * 0.9f / Width, z2), flat);
                to.Y += Lift;
                Pos[a] += (to - Pos[a]) * (0.22f * w);
            }
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }
    }
}
