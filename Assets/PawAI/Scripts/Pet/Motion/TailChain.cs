using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Đuôi có trọng lượng (24/12): dáng đuôi muốn có (sóng, vẫy, quấn...) là đích, từng khớp là 1 vật nặng chạy theo đích bằng lò xo, gốc chặt
    /// chóp lỏng, nên bé quay thì chóp đuôi văng trễ, dừng thì dội lại, gió thổi thì lay. Chiều dài từng đốt giữ nguyên (không giãn da),
    /// góc lệch so với dáng gốc có chặn. Khớp nào chạm mặt đất, vật cứng hay thân bé thì bị đẩy ra ngoài: đuôi không chìm đất, không xuyên người.
    /// Tính trong toạ độ thế giới, mét thật. C# thuần.
    /// </summary>
    public sealed class TailChain
    {
        private readonly CreatureRig _rig;
        private readonly int[] _bones;     // các đốt gốc → chóp
        private readonly int _tip;         // điểm chóp đuôi (con của đốt cuối), −1 = tự kéo dài
        private readonly Vector3[] _x, _v, _goal, _was, _slow, _lay;
        private readonly float[] _len;
        private bool _ready, _leant;
        private float _loosed = 1f;   // vừa rời món đang tựa (nhảy khỏi ghế) được bấy nhiêu giây

        public TailChain(CreatureRig rig, int[] bones, int tip)
        {
            _rig = rig;
            _bones = bones;
            _tip = tip;
            int n = bones.Length + 1;
            _x = new Vector3[n];
            _v = new Vector3[n];
            _goal = new Vector3[n];
            _was = new Vector3[n];
            _slow = new Vector3[n];
            _lay = new Vector3[n];
            _len = new float[bones.Length];
            _rot = new Quaternion[bones.Length];
            _dir = new Vector3[bones.Length];
        }

        /// <summary>Bán kính ống đuôi (m, cỡ gốc).</summary>
        public float Radius = 0.03f;

        /// <summary>Độ dày riêng từng khớp (gốc → chóp); null = dùng <see cref="Radius"/>, thon dần.</summary>
        public float[] Radii;

        private float Thick(int i) => Radii != null && i < Radii.Length ? Radii[i] : Radius * (1f - 0.35f * i / _bones.Length);

        /// <summary>Khối thân để đuôi khỏi xuyên qua: 2 đầu + bán kính (thế giới); bán kính 0 = không dùng.</summary>
        public Vector3 BodyA, BodyB;
        public float BodyRadius;

        /// <summary>Đang ngồi trên ván treo: tâm ván + hướng ngang + nửa bề ngang, nửa chiều sâu (thế giới). Ngoài ván thì không có mặt đất, đuôi buông xuống.</summary>
        public bool OnPlank;
        public Vector3 PlankAt, PlankRight;
        public float PlankHalf, PlankDeep;

        /// <summary>Mặt đỡ đuôi ngay dưới điểm `p`.</summary>
        private float Floor(Vector3 p, float ground)
        {
            if (!OnPlank) return ground;
            Vector3 d = p - PlankAt;
            float x = Math.Abs(Vector3.Dot(d, PlankRight)), z = Math.Abs(Vector3.Dot(d, new Vector3(-PlankRight.Z, 0f, PlankRight.X)));
            return ground - 0.6f * Math.Max(Smooth(0f, 0.12f, x - PlankHalf), Smooth(0f, 0.12f, z - PlankDeep));   // mép ván bo tròn: đuôi vắt qua êm
        }

        public void Reset() => _ready = false;

        /// <summary>Đốt đuôi vặn quanh trục của nó nhanh nhất bấy nhiêu độ mỗi giây.</summary>
        private const float TwistMost = 480f;

        private readonly Quaternion[] _rot;   // hướng từng đốt ở khung trước (hệ của rig)
        private readonly Vector3[] _dir;

        private Vector3 RestTip(int i)
        {
            if (i + 1 < _bones.Length) return _rig.Rest[_bones[i + 1]] - _rig.Rest[_bones[i]];
            if (_tip >= 0) return _rig.Rest[_tip] - _rig.Rest[_bones[i]];
            return i > 0 ? _rig.Rest[_bones[i]] - _rig.Rest[_bones[i - 1]] : new Vector3(0f, 0f, -0.05f);
        }

        /// <summary>
        /// Rig đã tính thuận với dáng đuôi muốn có. `ground` = mặt đất (y thế giới), `wind` = gia tốc gió (m/s²), `loose` 0..1 = thả lỏng (ngủ, trên không).
        /// </summary>
        public void Step(float dt, float scale, float ground, Vector3 wind, float loose, List<Solid> solids,
                         Func<Vector3, Vector3> toWorld, Func<Vector3, Vector3> toModelDir)
        {
            int n = _bones.Length;
            if (n < 2 || dt <= 0f) return;
            for (int i = 0; i < n; i++)
            {
                _goal[i] = toWorld(_rig.WorldPos[_bones[i]]);
                Vector3 r = RestTip(i);
                _len[i] = Math.Max(1e-4f, r.Length()) * scale;
                if (i == n - 1) _goal[n] = toWorld(_rig.WorldPos[_bones[i]] + Rotate(_rig.WorldRot[_bones[i]], r));
            }
            LayGoal(ground, scale, dt);
            bool fresh = false;
            if (!_ready || (_goal[0] - _was[0]).Length() > 0.6f)
            {
                _ready = true;
                fresh = true;
                for (int i = 0; i <= n; i++)
                {
                    _x[i] = _was[i] = _goal[i];
                    _v[i] = Vector3.Zero;
                }
            }
            bool leant = solids != null && solids.Count > 0;
            _loosed = _leant && !leant ? 0f : _loosed + dt;
            _leant = leant;
            int steps = Math.Max(1, (int)MathF.Ceiling(dt * 100f));
            float h = dt / steps;
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float)steps;
                Vector3 root = _x[0];
                _x[0] = Vector3.Lerp(_was[0], _goal[0], t);
                root = _x[0] - root;
                for (int i = 1; i <= n; i++)
                {
                    float k = i / (float)n;
                    Vector3 g = Vector3.Lerp(_was[i], _goal[i], t), gv = (_goal[i] - _was[i]) / dt;
                    float w = Lerp(26f, 9.5f, MathF.Sqrt(k)) * (1f - 0.35f * loose), z = Lerp(0.8f, 0.42f, k);
                    Vector3 a = (g - _x[i]) * (w * w) - (_v[i] - gv * Lerp(1f, 0.55f, k)) * (2f * z * w) + (wind + new Vector3(0f, -16f * loose, 0f)) * (k * (0.4f + 0.6f * k));
                    _v[i] += a * h;
                    float sp = _v[i].Length();
                    if (sp > 9f) _v[i] *= 9f / sp;
                    Vector3 p = _x[i] + _v[i] * h;
                    // chiều dài đốt không đổi + không gập quá mức so với dáng gốc
                    Vector3 want = g - Vector3.Lerp(_was[i - 1], _goal[i - 1], t);
                    want = want.LengthSquared() > 1e-10f ? Vector3.Normalize(want) : -Vector3.UnitZ;
                    p = _x[i - 1] + Limit(Direction(p - _x[i - 1], want), want, i == 1 ? 14f : 34f + 16f * k) * _len[i - 1];
                    if (_loosed < 0.35f)   // món đỡ vừa mất: đuôi thả xuống dần, không bật về dáng gốc trong 1 khung hình
                    {
                        Vector3 d = p - _x[i] - root;
                        float l = d.Length(), most = Lerp(1.2f, 7f, _loosed / 0.35f) * h;
                        if (l > most) p = _x[i - 1] + Direction(_x[i] + root + d * (most / l) - _x[i - 1], want) * _len[i - 1];
                    }
                    p = Collide(_x[i - 1], p, _len[i - 1], i, Thick(i) * scale, ground, solids);
                    _v[i] = Vector3.Lerp(_v[i], (p - _x[i]) / h, 0.5f);
                    _x[i] = p;
                }
            }
            for (int i = 0; i <= n; i++)
            {
                if (!Finite(_x[i]) || !Finite(_v[i]))
                {
                    _ready = false;
                    return;
                }
                _was[i] = _goal[i];
            }
            // đổi lại ra xoay của từng đốt
            for (int i = 0; i < n; i++)
            {
                _rig.FkBone(_bones[i]);
                Vector3 now = Rotate(_rig.WorldRot[_bones[i]], RestTip(i)), to = toModelDir(_x[i + 1] - _x[i]);
                Quaternion q = Quaternion.Normalize(FromTo(now, to) * _rig.WorldRot[_bones[i]]);
                Vector3 axis = Direction(to, Vector3.UnitZ);
                if (!fresh)   // đuôi trải trên đất có khi gần ngược hẳn dáng gốc: cách xoay ngắn nhất đổi bên đột ngột, vây đuôi lật nửa vòng trong 1 khung → cho vặn từ từ
                {
                    Quaternion carried = Quaternion.Normalize(FromTo(_dir[i], axis) * _rot[i]), d = q * Inv(carried);
                    float twist = 2f * MathF.Atan2(Vector3.Dot(new Vector3(d.X, d.Y, d.Z), axis), d.W) / Deg;
                    if (twist > 180f) twist -= 360f;
                    else if (twist < -180f) twist += 360f;
                    float most = TwistMost * dt;
                    if (MathF.Abs(twist) > most) q = Quaternion.Normalize(Axis(axis, Clamp(twist, -most, most)) * carried);
                }
                _rot[i] = q;
                _dir[i] = axis;
                _rig.SetWorldRot(_bones[i], q);
            }
            if (_tip >= 0) _rig.FkBone(_tip);
        }

        /// <summary>
        /// Dáng đuôi muốn tới mà đâm xuống đất (nằm, cuộn tròn) thì trải nó lên mặt đất trước: để nguyên thì lò xo kéo xuống, mặt đất đẩy lên,
        /// đốt đuôi dựng đứng rồi lật hướng trong 1 khung.
        /// </summary>
        private void LayGoal(float ground, float scale, float dt)
        {
            Vector3 from = _goal[0], old = _goal[0], along = Vector3.Zero;
            float deep = 0f, k = _ready ? 1f - MathF.Exp(-45f * dt) : 1f;
            for (int i = 1; i < _goal.Length; i++)
            {
                Vector3 g = _goal[i], d = g - old, p = from + d;
                old = g;
                float len = _len[i - 1], lay = Floor(g, ground) + Thick(i) * scale * 0.8f;
                deep = Math.Max(deep, lay - g.Y);
                float on = Smooth(0f, 0.3f * len, deep);   // 0 = chưa đốt nào chạm đất: giữ nguyên dáng gốc
                if (on > 0f)   // từ đốt chạm đất trở đi: độ cao theo dáng gốc (hoặc vừa nằm trên đất), phần còn lại của chiều dài trải ngang
                {
                    float rise = Clamp(Math.Max(g.Y, lay) - from.Y, -0.94f * len, 0.94f * len);
                    Vector3 flat = new Vector3(d.X, 0f, d.Z) + along * (0.35f * len * on);   // đốt chúc thẳng xuống: nối theo hướng đốt trước, không quay lung tung
                    if (flat.LengthSquared() < 1e-8f) flat = -Vector3.UnitZ;
                    p = Vector3.Lerp(p, from + Vector3.Normalize(flat) * MathF.Sqrt(Math.Max(0f, len * len - rise * rise)) + Vector3.UnitY * rise, on);
                }
                Vector3 run = new Vector3(p.X - from.X, 0f, p.Z - from.Z);
                if (run.LengthSquared() > 1e-8f) along = Vector3.Normalize(run);
                from = p;
                _slow[i] = Vector3.Lerp(_slow[i], p - g, k);   // 2 lớp trễ: thân vừa hạ tới đất thì đuôi trải ra êm
                _lay[i] = Vector3.Lerp(_lay[i], _slow[i], k);
                _goal[i] = g + _lay[i];
            }
        }

        /// <summary>
        /// Đưa khớp `p` (cách khớp trước `from` đúng `len`) ra khỏi thân bé, vật cứng, mặt đất mà không đổi chiều dài đốt: trượt theo mặt vật tới chỗ vừa chạm.
        /// Vài lượt vì đẩy khỏi vật này có thể chạm vật kia. Kiểm cả điểm giữa đốt: ống đuôi thẳng không cắt ngang góc tủ.
        /// </summary>
        private Vector3 Collide(Vector3 from, Vector3 p, float len, int i, float r, float ground, List<Solid> solids)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool hit = false;
                if (i >= 2 && BodyRadius > 0f)
                {
                    Vector3 ab = BodyB - BodyA;
                    float t = Clamp01(Vector3.Dot(p - BodyA, ab) / Math.Max(1e-8f, ab.LengthSquared()));
                    Vector3 d = p - (BodyA + ab * t);
                    float l = d.Length(), need = BodyRadius + r * 0.8f - l;
                    if (need > 1e-4f)
                    {
                        p = Slide(from, p, len, (l > 1e-4f ? d / l : Vector3.UnitY) * need);
                        hit = true;
                    }
                }
                if (solids != null)
                    for (int k = 0; k < solids.Count; k++)
                    {
                        if (solids[k].Push(p, r, out Vector3 push) && push.LengthSquared() > 1e-8f)
                        {
                            p = Slide(from, p, len, push);
                            hit = true;
                        }
                        if (solids[k].Push((from + p) * 0.5f, r, out push) && push.LengthSquared() > 1e-8f)
                        {
                            p = Slide(from, p, len, push * 1.6f);
                            hit = true;
                        }
                    }
                float lay = Floor(p, ground) + r * 0.8f;   // nằm trên đất: lông xẹp 1 chút
                if (p.Y < lay - 1e-4f)
                {
                    p = Slide(from, p, len, new Vector3(0f, lay - p.Y, 0f));
                    hit = true;
                }
                if (!hit) break;
            }
            return p;
        }

        /// <summary>Đẩy p theo `push` rồi xoay đốt quanh `from` cho đủ chiều dài: phần theo phương đẩy giữ đúng mức vừa ra khỏi vật, phần còn lại trượt dọc mặt vật.</summary>
        private static Vector3 Slide(Vector3 from, Vector3 p, float len, Vector3 push)
        {
            float m = push.Length();
            if (m < 1e-6f || len < 1e-6f) return p;
            Vector3 n = push / m, d = p - from;
            float c = Clamp((Vector3.Dot(d, n) + m) / len, -1f, 1f);
            Vector3 side = d - n * Vector3.Dot(d, n);
            if (side.LengthSquared() < 1e-6f * len * len)   // đâm thẳng vào mặt vật: vắt lên trên (mặt đất / trần thì vắt ngang)
            {
                Vector3 up = Math.Abs(n.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
                side = up - n * Vector3.Dot(up, n);
            }
            return from + (n * c + Vector3.Normalize(side) * MathF.Sqrt(Math.Max(0f, 1f - c * c))) * len;
        }

        private static Vector3 Direction(Vector3 d, Vector3 or)
        {
            float l = d.Length();
            return l > 1e-6f ? d / l : or;
        }

        /// <summary>Hướng d lệch so với `want` tối đa `deg` độ.</summary>
        private static Vector3 Limit(Vector3 d, Vector3 want, float deg)
        {
            float c = Vector3.Dot(d, want), lim = MathF.Cos(deg * Deg);
            if (c >= lim) return d;
            Vector3 side = d - want * c;
            float l = side.Length();
            if (l < 1e-5f) return want;
            return want * lim + side / l * MathF.Sqrt(Math.Max(0f, 1f - lim * lim));
        }
    }
}
