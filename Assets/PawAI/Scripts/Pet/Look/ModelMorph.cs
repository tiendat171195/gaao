using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>Nắn hình model theo DNA + phong cách: 0 / 1 = giữ nguyên hình gốc.</summary>
    public sealed class MorphLook
    {
        /// <summary>Hệ số cỡ mắt, dài / rộng tai (nắn lưới); cỡ đầu, dài chân, bề ngang thân, ngực (co giãn xương — ModelDress).</summary>
        public float Eye = 1f, EarLength = 1f, EarWidth = 1f, Head = 1f, Leg = 1f, Girth = 1f, Chest = 1f;

        /// <summary>Tai cụp ra trước (0..1), túm lông chóp tai (0..1), má phồng, mõm ngắn (+) / dài (−), gờ mày, bờm cổ (0..1).</summary>
        public float EarFold, EarTuft, Cheek, Muzzle, Brow, Ruff;

        /// <summary>Độ mập ống đuôi ở gốc, giữa, chóp.</summary>
        public float TailRoot = 1f, TailMid = 1f, TailTip = 1f;

        public static MorphLook For(PetDna dna, EvolutionStage stage, AdultForm form, PetStyle style)
        {
            dna = dna ?? new PetDna();
            var m = new MorphLook();
            float cute = style.Cute, cool = style.Cool;
            switch (dna.Ear)
            {
                case EarType.Pointed: m.EarLength = 1.16f; m.EarWidth = 0.95f; break;
                case EarType.Round: m.EarLength = 0.84f; m.EarWidth = 1.2f; break;
                case EarType.Folded: m.EarLength = 0.86f; m.EarWidth = 1.06f; m.EarFold = 1f; break;
                default: m.EarLength = 1.06f; m.EarWidth = 1.08f; m.EarTuft = 0.7f; break;   // "vây": tai loe, chóp có túm lông
            }
            switch (dna.Tail)
            {
                case TailType.Fox: m.TailRoot = 1.1f; m.TailMid = 1.75f; m.TailTip = 1.3f; break;
                case TailType.Tuft: m.TailRoot = 0.92f; m.TailMid = 0.78f; m.TailTip = 1.7f; break;
                case TailType.Puff: m.TailRoot = 1.35f; m.TailMid = 1.6f; m.TailTip = 1.75f; break;
                case TailType.Fin: m.TailRoot = 1.15f; m.TailMid = 0.95f; m.TailTip = 0.75f; break;
                default: m.TailMid = 1.12f; m.TailTip = 1.05f; break;
            }
            switch (dna.EyeShape)
            {
                case EyeShape.Round: m.Eye = 1.06f; break;
                case EyeShape.Puppy: m.Eye = 1.08f; break;
                case EyeShape.Sharp: m.Eye = 0.97f; break;
            }
            m.Head = 0.89f + dna.HeadSize / 15f * 0.22f;
            m.Leg = 0.86f + dna.LegLength / 15f * 0.28f;
            m.Girth = 0.92f + dna.Chubby / 15f * 0.17f;
            m.Cheek = (dna.Chubby / 15f - 0.35f) * 0.7f;
            m.Muzzle = dna.Mouth == 2 ? -0.35f : dna.Mouth == 0 ? 0.2f : 0f;
            if ((Species)dna.Species == Species.Cat && dna.Variant == 5)   // Linh Miêu: bờm má + túm lông tai
            {
                m.EarTuft = 1f;
                m.EarLength = Math.Max(1.1f, m.EarLength);
                m.EarFold = 0f;
                m.Ruff = 0.55f;
                m.Cheek += 0.35f;
            }

            // dễ thương: mắt + đầu to, má phính, mõm ngắn, chân lùn; ngầu: gờ mày, tai dài, ngực nở, bờm cổ, chân dài
            m.Eye *= 1f + 0.2f * cute + 0.02f * cool;
            m.Cheek += 0.7f * cute - 0.35f * cool;
            m.Muzzle += 0.55f * cute - 0.2f * cool;
            m.Head *= 1f + 0.07f * cute - 0.03f * cool;
            m.Leg *= 1f - 0.07f * cute + 0.07f * cool;
            m.Chest *= 1f + 0.09f * cool;
            m.Brow = 0.9f * cool * (1f - 0.3f * cute);
            m.EarLength *= 1f + 0.12f * cool;
            m.Ruff += 0.55f * cool * (stage >= EvolutionStage.Teen ? 1f : 0.4f);
            if (form != AdultForm.None && stage >= EvolutionStage.Adult)
            {
                // có sừng / vây / giáp / bờm sẵn: nắn nhẹ thôi kẻo méo đồ trang trí
                m.Ruff *= stage == EvolutionStage.Ultimate ? 0f : 0.35f;
                if (form == AdultForm.Steel || form == AdultForm.Water || stage == EvolutionStage.Ultimate)
                {
                    m.EarFold = 0f;
                    m.EarLength = 1f + (m.EarLength - 1f) * 0.3f;
                    m.EarWidth = 1f + (m.EarWidth - 1f) * 0.3f;
                    m.EarTuft *= 0.4f;
                }
                m.TailTip = 1f;   // chóp đuôi có lửa / vây
                m.TailMid = 1f + (m.TailMid - 1f) * 0.6f;
            }
            return m;
        }
    }

    /// <summary>Mốc trên model (toạ độ model: +Y lên, +Z trước mặt).</summary>
    public sealed class MorphAnchors
    {
        public struct Eye
        {
            public Vector3 Center, Normal, Up;
            public float A, B;
        }

        /// <summary>2 mắt, x nhỏ trước.</summary>
        public Eye[] Eyes;
        public Vector3 Mouth, Neck, Chest;

        /// <summary>Chóp mũi trên mặt lưới (<see cref="FindNose"/>).</summary>
        public Vector3 Nose;

        /// <summary>Gốc + chóp 2 tai (trùng thứ tự trọng số Ear0 / Ear1).</summary>
        public Vector3 Ear0, Ear0Tip, Ear1, Ear1Tip;

        /// <summary>Các khớp đuôi từ gốc tới chóp.</summary>
        public Vector3[] Tail;

        public float EyeGap => Vector3.Distance(Eyes[0].Center, Eyes[1].Center);

        /// <summary>
        /// Tìm mũi: đỉnh nhô ra trước nhất ở giữa mặt, dưới 2 mắt; miệng ngay dưới mũi. Không dùng xương socket_mouth vì model ngoái đầu sẵn
        /// (Teen trở lên) có xương đó nằm giữa thân, lệch khỏi mặt. Cùng cách với Tools/Blender/coat_masks.py.
        /// </summary>
        public void FindNose(IReadOnlyList<Vector3> pos)
        {
            Vector3 mid = (Eyes[0].Center + Eyes[1].Center) * 0.5f, right = Eyes[1].Center - Eyes[0].Center;
            float d = EyeGap, best = float.MinValue;
            right.Y = 0f;
            right = Vector3.Normalize(right);
            Vector3 fwd = Vector3.Cross(right, Vector3.UnitY);
            if (Vector3.Dot(fwd, Eyes[0].Normal + Eyes[1].Normal) < 0f) fwd = -fwd;
            Nose = mid + fwd * (0.4f * d) - Vector3.UnitY * (0.5f * d);
            for (int i = 0; i < pos.Count; i++)
            {
                Vector3 q = (pos[i] - mid) / d;
                if (q.Y > -0.12f || q.Y < -1.1f || Math.Abs(Vector3.Dot(q, right)) > 0.22f) continue;
                float z = Vector3.Dot(q, fwd);
                if (z <= best || z > 1.6f) continue;
                best = z;
                Nose = pos[i];
            }
            Mouth = Nose - Vector3.UnitY * (0.22f * d);
        }
    }

    /// <summary>
    /// Nắn đỉnh lưới lúc nghỉ (C# thuần, chạy 1 lần khi dựng bé): mắt to / nhỏ, tai dài / tròn / cụp / có túm lông, má phính, mõm ngắn, gờ mày, bờm cổ,
    /// đuôi xù / thon / bông. Phép nắn là hàm trơn của vị trí + trọng số vùng, nên 2 đỉnh trùng chỗ ở đường nối UV luôn dời như nhau (không hở lưới);
    /// pháp tuyến tính lại theo đạo hàm của phép nắn nên không lộ đường nối.
    /// </summary>
    public static class ModelMorph
    {
        /// <summary>Trọng số vùng của 1 đỉnh (từ trọng số xương): đầu (gồm tai), tai trái / phải, đuôi.</summary>
        public struct Zone
        {
            public float Head, Ear0, Ear1, Tail;
        }

        public static void Apply(Vector3[] pos, Vector3[] nrm, IReadOnlyList<Zone> zones, MorphAnchors a, MorphLook m)
        {
            if (pos == null || zones == null || a?.Eyes == null || a.Eyes.Length != 2 || m == null || zones.Count != pos.Length) return;
            var f = new Field(a, m);
            float eps = Math.Max(1e-5f, a.EyeGap * 0.01f);
            for (int i = 0; i < pos.Length; i++)
            {
                Vector3 p = pos[i];
                Zone z = zones[i];
                Vector3 q = f.At(p, z);
                if (!Finite(q)) continue;
                if (nrm != null && i < nrm.Length && nrm[i].LengthSquared() > 1e-8f)
                {
                    Vector3 n = Vector3.Normalize(nrm[i]);
                    Vector3 t = Vector3.Normalize(Vector3.Cross(n, Math.Abs(n.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
                    Vector3 b = Vector3.Cross(n, t);
                    Vector3 c = Vector3.Cross(f.At(p + t * eps, z) - q, f.At(p + b * eps, z) - q);
                    if (c.LengthSquared() > 1e-16f && Finite(c)) nrm[i] = Vector3.Normalize(c);
                }
                pos[i] = q;
            }
        }

        /// <summary>Phép nắn đặt lên 1 điểm (dùng cho điểm lẻ: tâm mắt, tấm mí).</summary>
        public static Vector3 Point(Vector3 p, Zone z, MorphAnchors a, MorphLook m) => new Field(a, m).At(p, z);

        private sealed class Field
        {
            private readonly MorphAnchors _a;
            private readonly MorphLook _m;
            private readonly float _d;
            private readonly Vector3 _right, _fwd, _neck, _neckAxis;
            private readonly Vector3[] _curve;

            public Field(MorphAnchors a, MorphLook m)
            {
                _a = a;
                _m = m;
                _d = a.EyeGap;
                Vector3 r = a.Eyes[1].Center - a.Eyes[0].Center;
                r.Y = 0f;
                _right = r.LengthSquared() > 1e-10f ? Vector3.Normalize(r) : Vector3.UnitX;
                _fwd = Vector3.Cross(_right, Vector3.UnitY);
                if (Vector3.Dot(_fwd, a.Eyes[0].Normal + a.Eyes[1].Normal) < 0f) _fwd = -_fwd;
                _neck = Vector3.Lerp(a.Neck, a.Chest, 0.35f);
                Vector3 ax = a.Neck - a.Chest;
                _neckAxis = ax.LengthSquared() > 1e-10f ? Vector3.Normalize(ax) : Vector3.UnitY;
                if (a.Tail != null && a.Tail.Length >= 2) _curve = Curve(a.Tail, 32);
            }

            /// <summary>Đường cong Catmull-Rom qua các khớp, chia đều theo chiều dài.</summary>
            private static Vector3[] Curve(Vector3[] c, int count)
            {
                var fine = new List<Vector3>();
                for (int i = 0; i + 1 < c.Length; i++)
                    for (int k = 0; k < 12; k++) fine.Add(CatmullRom(c[Math.Max(0, i - 1)], c[i], c[i + 1], c[Math.Min(c.Length - 1, i + 2)], k / 12f));
                fine.Add(c[c.Length - 1]);
                float total = 0f;
                for (int i = 1; i < fine.Count; i++) total += Vector3.Distance(fine[i - 1], fine[i]);
                var o = new Vector3[count];
                o[0] = fine[0];
                float run = 0f;
                int at = 1;
                for (int i = 1; i < fine.Count && at < count; i++)
                {
                    float d = Vector3.Distance(fine[i - 1], fine[i]);
                    while (at < count && run + d >= total * at / (count - 1) - 1e-6f)
                    {
                        o[at] = Vector3.Lerp(fine[i - 1], fine[i], d > 1e-9f ? Clamp((total * at / (count - 1) - run) / d, 0f, 1f) : 0f);
                        at++;
                    }
                    run += d;
                }
                while (at < count) o[at++] = fine[fine.Count - 1];
                return o;
            }

            private static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
                0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

            public Vector3 At(Vector3 p, Zone z)
            {
                if (z.Ear0 > 0.01f) p = Ear(p, _a.Ear0, _a.Ear0Tip, z.Ear0);
                if (z.Ear1 > 0.01f) p = Ear(p, _a.Ear1, _a.Ear1Tip, z.Ear1);
                if (z.Tail > 0.01f) p = Tail(p, z.Tail);
                float face = z.Head * (1f - Math.Min(1f, z.Ear0 + z.Ear1));
                if (face > 0.01f) p = Face(p, face);
                if (_m.Ruff > 0.01f && z.Tail < 0.5f) p = Ruff(p, 1f - 0.85f * z.Head);
                return p;
            }

            private Vector3 Ear(Vector3 p, Vector3 root, Vector3 tip, float w)
            {
                Vector3 ax = tip - root;
                float len = ax.Length();
                if (len < 1e-5f) return p;
                ax /= len;
                float t = Vector3.Dot(p - root, ax) / len;
                Vector3 side = p - root - ax * (t * len);
                float up = Smooth(-0.1f, 0.35f, t) * w;
                float wide = 1f + (_m.EarWidth - 1f) * up * (1f + 0.8f * Smooth(0.4f, 0.9f, t));
                float tuft = Smooth(0.7f, 1f, t) * _m.EarTuft;
                float tall = Math.Max(t, 0f) * (_m.EarLength - 1f) + tuft * 0.3f * Math.Max(0f, t - 0.7f) / 0.3f;
                side *= wide * (1f - 0.45f * tuft * w);
                p = root + ax * ((t + tall * w) * len) + side;
                if (_m.EarFold > 0f)
                {
                    const float hinge = 0.34f;   // gập ra trước từ chỗ này lên chóp
                    float over = Smooth(hinge, hinge + 0.3f, t) * w * _m.EarFold;
                    if (over > 0f)
                    {
                        Vector3 h = root + ax * (hinge * len);
                        Quaternion q = Quaternion.CreateFromAxisAngle(_right, FoldSign(ax) * 2.05f * over);
                        p = h + Vector3.Transform(p - h, q);
                    }
                }
                return p;
            }

            /// <summary>Chiều quay quanh trục ngang đưa chóp tai ra phía trước.</summary>
            private float FoldSign(Vector3 ax)
            {
                Vector3 t = Vector3.Transform(ax, Quaternion.CreateFromAxisAngle(_right, 0.2f));
                return Vector3.Dot(t - ax, _fwd) > 0f ? 1f : -1f;
            }

            /// <summary>
            /// Phóng quanh trục đuôi. Trục = đường cong mượt qua các khớp, điểm bám = trung bình mềm của các điểm gần nhất: lấy đúng 1 điểm gần nhất
            /// trên đường gấp khúc thì ở mặt lõm của khúc cong 2 đỉnh kề bám vào 2 đốt khác nhau, lưới gập ngược thành lỗ thủng.
            /// </summary>
            private Vector3 Tail(Vector3 p, float w)
            {
                if (_curve == null) return p;
                float best = float.MaxValue;
                for (int i = 0; i < _curve.Length; i++) best = Math.Min(best, Vector3.DistanceSquared(p, _curve[i]));
                float soft = 0.45f * best + 1e-8f, sum = 0f, at = 0f;
                Vector3 on = Vector3.Zero;
                for (int i = 0; i < _curve.Length; i++)
                {
                    float g = (float)Math.Exp(-(Vector3.DistanceSquared(p, _curve[i]) - best) / soft);
                    sum += g;
                    on += _curve[i] * g;
                    at += i * g;
                }
                on /= sum;
                at /= sum * (_curve.Length - 1);
                float k = at < 0.5f ? Mix(_m.TailRoot, _m.TailMid, Smooth(0.05f, 0.5f, at)) : Mix(_m.TailMid, _m.TailTip, Smooth(0.5f, 0.92f, at));
                k = 1f + (k - 1f) * w * Smooth(0f, 0.22f, at);   // gốc đuôi giữ nguyên cho liền mông
                return on + (p - on) * k;
            }

            private Vector3 Face(Vector3 p, float w)
            {
                // má phính + mõm + gờ mày
                for (int e = 0; e < 2; e++)
                {
                    MorphAnchors.Eye eye = _a.Eyes[e];
                    Vector3 outer = _right * (e == 0 ? -1f : 1f);
                    if (Math.Abs(_m.Cheek) > 0.01f)
                    {
                        Vector3 c = eye.Center + outer * (0.42f * _d) - Vector3.UnitY * (0.55f * _d) - _fwd * (0.3f * _d);
                        float g = Bell(p, c, 0.95f * _d) * w;
                        p += (outer * 0.85f - Vector3.UnitY * 0.2f + _fwd * 0.18f) * (0.15f * _d * _m.Cheek * g);
                    }
                    if (_m.Brow > 0.01f)
                    {
                        Vector3 c = eye.Center + eye.Up * (eye.B * 1.55f) - outer * (eye.A * 0.35f);
                        float g = Bell(p, c, eye.A * 1.5f) * w;
                        p += (_fwd * 0.75f - Vector3.UnitY * 0.45f) * (0.11f * _d * _m.Brow * g);
                    }
                }
                if (Math.Abs(_m.Muzzle) > 0.01f)
                {
                    float g = Bell(p, _a.Mouth + Vector3.UnitY * (0.08f * _d), 0.85f * _d) * w;
                    p -= _fwd * (0.16f * _d * _m.Muzzle * g);
                }
                // mắt: phóng quanh tâm trong mặt phẳng mắt (ảnh / mắt vẽ bằng shader phóng theo vì bám toạ độ nghỉ)
                if (Math.Abs(_m.Eye - 1f) > 0.002f)
                    for (int e = 0; e < 2; e++)
                    {
                        MorphAnchors.Eye eye = _a.Eyes[e];
                        Vector3 v = p - eye.Center;
                        float depth = Vector3.Dot(v, eye.Normal);
                        Vector3 flat = v - eye.Normal * depth;
                        float g = 1f - Smooth(1.05f * eye.A, Math.Min(2.3f * eye.A, 0.62f * _d), flat.Length());
                        g *= 1f - Smooth(1.2f * eye.A, 2.6f * eye.A, Math.Abs(depth));
                        p += flat * ((_m.Eye - 1f) * g * w);
                    }
                return p;
            }

            /// <summary>Bờm cổ: nở quanh cổ - ngực, mép xù thành túm.</summary>
            private Vector3 Ruff(Vector3 p, float w)
            {
                Vector3 v = p - _neck;
                float along = Vector3.Dot(v, _neckAxis);
                Vector3 radial = v - _neckAxis * along;
                float r = radial.Length();
                if (r < 1e-5f) return p;
                float g = Bell(p, _neck + _fwd * (0.35f * _d), 2.1f * _d) * w;
                if (g <= 0.001f) return p;
                float ang = (float)Math.Atan2(Vector3.Dot(radial, _right), Vector3.Dot(radial, _fwd));
                float tuft = 0.72f + 0.28f * (float)Math.Sin(ang * 9f + along / _d * 5f);
                return p + radial / r * (0.24f * _d * _m.Ruff * g * tuft) - Vector3.UnitY * (0.07f * _d * _m.Ruff * g * tuft);
            }
        }

        // ------------------------------------------------------------------

        /// <summary>Quả chuông trơn: 1 ở tâm, 0 từ bán kính r.</summary>
        private static float Bell(Vector3 p, Vector3 c, float r)
        {
            float t = 1f - Vector3.DistanceSquared(p, c) / (r * r);
            return t <= 0f ? 0f : t * t * (3f - 2f * t);
        }

        private static float Smooth(float a, float b, float v)
        {
            if (b <= a) return v < a ? 0f : 1f;
            float t = Clamp((v - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static float Mix(float a, float b, float t) => a + (b - a) * t;
        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        private static bool Finite(Vector3 v) => !float.IsNaN(v.X + v.Y + v.Z) && !float.IsInfinity(v.X + v.Y + v.Z);
    }
}
