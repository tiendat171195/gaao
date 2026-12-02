using System;
using System.Collections.Generic;
using System.Numerics;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Dựng bản vẽ kỹ thuật (SpeciesBlueprint) cho 1 con thú từ DNA + dạng Adult + dáng theo chỉ số + giai đoạn (Phase 19, C# thuần).
    /// Phong cách "chibi": đầu to, mắt to, thân tròn — dễ thương; nét ngầu theo loài / biến thể / chỉ số: nanh, móng, mày cau, sừng,
    /// lửa, giáp. Bé (Baby / Child) luôn dễ thương: đầu to hơn, chân ngắn, nét dữ mờ đi; lớn lên nét dữ mới rõ.
    /// Gene chung được mỗi loài hiểu theo kiểu riêng (vd gene tai của chim = mào lông, của rắn = mang bành, của rùa = gai mai).
    /// Mọi xương đứng yên không xoay (chỉ có vị trí) để model ngoài dễ khớp; bộ phận có góc xoay riêng.
    /// </summary>
    public static partial class BlueprintBuilder
    {
        private static readonly string[] EyeHex =
        {
            "#2FB3C2", "#E9B23B", "#58A6E6", "#4B3621", "#4CC38A", "#A66BFF", "#F28C28", "#F06AA8", "#2E6BD8", "#F4C430", "#8FD3C0", "#8A5A3B",
        };

        /// <summary>Dựng bản vẽ. form = dạng Adult (hệ) do tiến hóa quyết định — chỉ có tác dụng từ Adult.</summary>
        public static SpeciesBlueprint Build(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            if (dna == null) throw new ArgumentNullException(nameof(dna));
            SpeciesDef def = SpeciesCatalog.Of(dna);
            SpeciesVariant v = def.Variant(dna.Variant);
            var c = new Ctx(dna, def, v, stage, form, shape);
            switch (def.Plan)
            {
                case BodyPlan.Hopper: c.Rabbit(); break;
                case BodyPlan.GroundBird:
                case BodyPlan.Flyer: c.Bird(); break;
                case BodyPlan.Serpent: c.Snake(); break;
                case BodyPlan.Shelled: c.Turtle(); break;
                case BodyPlan.Dragon: c.Dragon(); break;
                default: c.Quadruped(); break;
            }
            c.Finish();
            return c.B;
        }

        private static StatsConfig _defaultStats;

        /// <summary>Dựng bản vẽ 1 lệnh: dáng thân tự tính theo giai đoạn + dạng (cfg null = số mặc định của game).</summary>
        public static SpeciesBlueprint For(PetDna dna, EvolutionStage stage, AdultForm form, StatsConfig cfg = null)
        {
            cfg = cfg ?? (_defaultStats ?? (_defaultStats = GameConfig.CreateDefault().Stats));
            return Build(dna, stage, form, BodyShapeRules.ShapeFor(dna, stage, form, cfg));
        }

        /// <summary>Hệ số cỡ theo giai đoạn (Baby nhỏ, Ultimate to nhất).</summary>
        public static float StageScale(EvolutionStage s) =>
            s == EvolutionStage.Baby ? 0.72f : s == EvolutionStage.Child ? 0.84f : s == EvolutionStage.Teen ? 0.94f : s == EvolutionStage.Ultimate ? 1.08f : 1f;

        /// <summary>Hệ số cỡ theo gene Size: 0 vừa, 1 nhỏ, 2 to, 3 rất to.</summary>
        public static float SizeScale(int gene) => gene == 1 ? 0.92f : gene == 2 ? 1.08f : gene == 3 ? 1.16f : 1f;

        /// <summary>Nét thêm theo hệ khi lớn tới Adult (biến thể thường lớn lên theo hệ nào thì có nét hệ đó).</summary>
        public static VariantFeature FormFeatures(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return VariantFeature.EmberMarks;
                case AdultForm.Water: return VariantFeature.WaterFins;
                case AdultForm.Light: return VariantFeature.StarGlow;
                case AdultForm.Steel: return VariantFeature.MetalPlates;
                case AdultForm.Shadow: return VariantFeature.ShadowWisps | VariantFeature.GlowEyes;
                default: return VariantFeature.None;
            }
        }

        /// <summary>Màu phát sáng theo hệ.</summary>
        public static string GlowOf(AdultForm f, string fallback)
        {
            switch (f)
            {
                case AdultForm.Fire: return "#FF9A3C";
                case AdultForm.Water: return "#7FDBFF";
                case AdultForm.Light: return "#FFF0A0";
                case AdultForm.Steel: return "#DCE6F0";
                case AdultForm.Shadow: return "#C59BFF";
                default: return fallback;
            }
        }

        // ================================================================== hình học dùng chung (quy ước Unity: Euler độ, Z → X → Y)

        /// <summary>1 elip (bộ phận Sphere) để đặt hoa văn / giáp bám đúng mặt da: tâm + bán trục, local theo xương.</summary>
        private struct Ell
        {
            public string Bone;
            public Vector3 C, R;

            public Ell(string bone, Vector3 center, Vector3 size)
            {
                Bone = bone;
                C = center;
                R = size * 0.5f;
            }
        }

        private static Vector3 Unit(Vector3 v)
        {
            float l = v.Length();
            return l < 1e-6f ? Vector3.UnitY : v / l;
        }

        /// <summary>Điểm trên mặt elip theo hướng `dir` (hướng trong không gian đã chia bán trục) + pháp tuyến ra ngoài.</summary>
        private static Vector3 SurfacePoint(Ell e, Vector3 dir, out Vector3 normal)
        {
            Vector3 d = Unit(dir);
            normal = Unit(new Vector3(d.X / e.R.X, d.Y / e.R.Y, d.Z / e.R.Z));
            return e.C + new Vector3(e.R.X * d.X, e.R.Y * d.Y, e.R.Z * d.Z);
        }

        /// <summary>Hệ số mặt cắt của elip tại z local (1 = giữa, 0 = ngoài mép).</summary>
        private static float Section(Ell e, float localZ)
        {
            float t = (localZ - e.C.Z) / e.R.Z;
            return Math.Abs(t) >= 0.96f ? 0f : (float)Math.Sqrt(1f - t * t);
        }

        /// <summary>Góc Euler quay trục +Y local về hướng v (không quan tâm trục Z).</summary>
        internal static Vector3 AlignY(Vector3 v)
        {
            float len = v.Length();
            if (len < 1e-5f) return Vector3.Zero;
            Vector3 d = v / len;
            float theta = (float)(Math.Acos(Math.Max(-1f, Math.Min(1f, d.Y))) * 180.0 / Math.PI);
            float phi = (float)(Math.Atan2(d.X, d.Z) * 180.0 / Math.PI);
            return new Vector3(theta, phi, 0f);
        }

        /// <summary>Góc Euler để trục +Y local hướng đúng theo `up`, trục +Z local hướng gần `face` nhất (mặt dẹt của tai / cánh / vây).</summary>
        private static Vector3 Orient(Vector3 up, Vector3 face)
        {
            Vector3 u = Unit(up);
            Vector3 f = face - u * Vector3.Dot(face, u);
            if (f.LengthSquared() < 1e-8f)
            {
                Vector3 alt = Math.Abs(u.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitY;
                f = alt - u * Vector3.Dot(alt, u);
            }
            f = Unit(f);
            Vector3 r = Vector3.Cross(u, f);
            double a = Math.Asin(Math.Max(-1f, Math.Min(1f, -f.Y))), b, c;
            if (Math.Abs(f.Y) < 0.9999f)
            {
                b = Math.Atan2(f.X, f.Z);
                c = Math.Atan2(r.Y, u.Y);
            }
            else
            {
                b = Math.Atan2(-r.Z, r.X);
                c = 0.0;
            }
            const double k = 180.0 / Math.PI;
            return new Vector3((float)(a * k), (float)(b * k), (float)(c * k));
        }

        /// <summary>Góc Euler để trục +Z local hướng đúng theo pháp tuyến `n` (mặt nhìn ra ngoài), trục +Y gần `upHint` nhất.</summary>
        private static Vector3 Facing(Vector3 n, Vector3 upHint)
        {
            Vector3 z = Unit(n);
            Vector3 y = upHint - z * Vector3.Dot(upHint, z);
            if (y.LengthSquared() < 1e-8f) y = Vector3.UnitZ - z * z.Z;
            return Orient(y, z);
        }

        private static Vector3 RotX(Vector3 v, float deg)
        {
            double r = deg * Math.PI / 180.0;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new Vector3(v.X, c * v.Y - s * v.Z, s * v.Y + c * v.Z);
        }

        private static Vector3 RotY(Vector3 v, float deg)
        {
            double r = deg * Math.PI / 180.0;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new Vector3(c * v.X + s * v.Z, v.Y, -s * v.X + c * v.Z);
        }

        private static Vector3 RotZ(Vector3 v, float deg)
        {
            double r = deg * Math.PI / 180.0;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new Vector3(c * v.X - s * v.Y, s * v.X + c * v.Y, v.Z);
        }

        /// <summary>Quay vector v theo góc Euler kiểu Unity (Quaternion.Euler = Ry · Rx · Rz).</summary>
        private static Vector3 RotEuler(Vector3 e, Vector3 v) => RotY(RotX(RotZ(v, e.Z), e.X), e.Y);

        /// <summary>Hướng ra sau (−Z) ngẩng lên `elevation` độ, xoè ngang `yaw` độ (lông đuôi, ngọn lông).</summary>
        private static Vector3 BackDir(float elevation, float yaw)
        {
            double el = elevation * Math.PI / 180.0;
            Vector3 hb = RotY(-Vector3.UnitZ, yaw);
            return hb * (float)Math.Cos(el) + Vector3.UnitY * (float)Math.Sin(el);
        }

        // ================================================================== ngữ cảnh dựng

        private sealed partial class Ctx
        {
            public readonly SpeciesBlueprint B = new SpeciesBlueprint();
            private readonly PetDna _d;
            private readonly SpeciesDef _def;
            private readonly SpeciesVariant _v;
            private readonly BodyShape _s;
            private readonly EvolutionStage _stage;

            // tỉ lệ chung (đã gồm gene + dáng theo chỉ số + giai đoạn)
            private readonly float _headK, _bodyW, _legL, _legT, _tailL, _young, _fierce;

            // Phase 20: dạng Loài × Hệ (từ Adult) — màu + nét riêng của dạng
            private readonly SpeciesForm _form;

            // đầu thứ nhất (vòng hào quang, đỉnh đầu) + 2 khối thân thú 4 chân (hoa văn / giáp bám mặt da)
            private float _hs;
            private Ell _skull, _rear, _chest;

            public Ctx(PetDna d, SpeciesDef def, SpeciesVariant v, EvolutionStage stage, AdultForm form, BodyShape shape)
            {
                _d = d;
                _def = def;
                _v = v;
                _s = shape;
                _stage = stage;
                B.Species = def.Id;
                B.Plan = def.Plan;
                B.VariantIndex = v?.Index ?? 0;
                B.Name = v?.Name ?? def.Name;
                B.Stage = stage;
                B.Shape = shape;
                AdultForm element = stage >= EvolutionStage.Adult ? form : AdultForm.None;   // Phase 20: hệ do tiến hóa quyết định
                _form = SpeciesForms.Get(def.Id, element);
                B.Element = element;
                if (_form != null) B.Name = _form.Name;
                B.Features = (v?.Features ?? VariantFeature.None) | (_form != null ? _form.Features | FormFeatures(element) : VariantFeature.None);
                B.Heads = v?.Heads ?? 1;
                B.Scale = def.Size * SizeScale(d.Size) * StageScale(stage);
                _young = stage == EvolutionStage.Baby ? 1f : stage == EvolutionStage.Child ? 0.6f : stage == EvolutionStage.Teen ? 0.25f : 0f;
                _fierce = shape.Muscle * (1f - 0.75f * _young);   // bé thì nét dữ (mày cau, nanh, móng) mờ đi
                _headK = (0.9f + d.HeadSize / 15f * 0.2f) * (1f + 0.3f * _young);
                _bodyW = (0.9f + d.Chubby / 15f * 0.2f) * (1f + shape.Bulk * 0.25f - shape.Slim * 0.18f + shape.Muscle * 0.06f) * (1f - 0.06f * _young);
                _legL = (0.88f + d.LegLength / 15f * 0.24f) * (1f + shape.Slim * 0.15f - shape.Bulk * 0.08f) * (1f - 0.22f * _young);
                _legT = 1f + shape.Bulk * 0.25f + shape.Muscle * 0.2f - shape.Slim * 0.15f;
                _tailL = (1f + shape.Slim * 0.2f) * (1f - 0.2f * _young);
                Palette(element);
            }

            // ---------------------------------------------------------------- màu

            private void Palette(AdultForm element)
            {
                string main = _v?.Main;
                if (string.IsNullOrEmpty(main))
                {
                    string[] pal = _def.Palette;
                    main = pal.Length > 0 ? pal[_d.FurHue % pal.Length] : "#C8A27A";
                    main = PetColor.Hex(main).Scale(0.92f + _d.FurVal / 7f * 0.16f).ToHex();   // gene độ sáng: đậm / nhạt hơn chút
                }
                PetColor m = PetColor.Hex(main);
                if (Has(VariantFeature.Panda)) m = PetColor.Hex("#F5F3EF");
                string second = _v?.Second ?? PetColor.Lerp(m, PetColor.White, 0.55f + _d.BellyTone * 0.1f).ToHex();
                string accent = _v?.Accent ?? SpeciesCatalog.AccentColors[_d.Accent % SpeciesCatalog.AccentColors.Length];
                if (_form != null)   // Phase 20: lớn lên thành dạng nào thì mang màu của dạng đó (giữ 1 chút màu lông lúc bé cho mỗi bé 1 khác)
                {
                    m = PetColor.Lerp(PetColor.Hex(_form.Main), m, 0.12f);
                    second = PetColor.Lerp(PetColor.Hex(_form.Second), PetColor.Hex(second), 0.1f).ToHex();
                    accent = _form.Accent;
                }
                PetColor dark = Has(VariantFeature.Panda) ? PetColor.Hex("#262326") : PetColor.Lerp(m, PetColor.Black, 0.6f);
                Set(ColorSlot.Main, m.ToHex());
                Set(ColorSlot.Second, second);
                Set(ColorSlot.Accent, accent);
                Set(ColorSlot.Dark, dark.ToHex());
                Set(ColorSlot.Pattern, _form != null && _def.Id == Species.Tiger ? _form.Accent
                                       : _def.Id == Species.Tiger || Has(VariantFeature.WhiteCoat) ? "#2B2420" : PetColor.Lerp(m, PetColor.Black, 0.42f + _d.PatternHue * 0.03f).ToHex());
                Set(ColorSlot.Eye, EyeHex[_d.EyeColor % EyeHex.Length]);
                Set(ColorSlot.Pupil, "#1E1A22");
                Set(ColorSlot.White, "#FFFFFF");
                Set(ColorSlot.Nose, _def.Id == Species.Cat || _def.Id == Species.Rabbit ? "#E88A9A" : "#2E2428");
                Set(ColorSlot.Tongue, "#E8667A");
                Set(ColorSlot.Beak, _def.Id == Species.Eagle ? "#F2C94C" : _def.Id == Species.Turtle ? PetColor.Lerp(m, dark, 0.5f).ToHex() : "#F0A93A");
                Set(ColorSlot.Claw, Has(VariantFeature.MetalClaws) ? "#C9D1D9" : PetColor.Lerp(dark, PetColor.Black, 0.3f).ToHex());
                Set(ColorSlot.Horn, Has(VariantFeature.UnicornHorn) ? "#FFF4FA" : Has(VariantFeature.MetalPlates) ? "#B8C2CC" : "#F3E2C7");
                Set(ColorSlot.Comb, element == AdultForm.Fire ? "#FF5A2A" : element == AdultForm.Water ? "#4FB3E8" : "#E23B3B");
                Set(ColorSlot.Shell, Has(VariantFeature.CrystalShell) ? "#BFF3EE" : Has(VariantFeature.LavaShell) ? "#3E322E" : PetColor.Lerp(m, dark, 0.35f).ToHex());
                Set(ColorSlot.Membrane, PetColor.Lerp(m, PetColor.Hex(second), 0.55f).ToHex());
                Set(ColorSlot.Glow, _form != null ? _form.Glow : GlowOf(element, accent));
                Set(ColorSlot.Inner, "#F2B3AC");
            }

            private void Set(ColorSlot slot, string hex) => B.Colors[slot] = hex;

            private bool Has(VariantFeature f) => (B.Features & f) != 0;

            // ---------------------------------------------------------------- xương + bộ phận

            private void Bone(string name, string parent, float x, float y, float z) =>
                B.Bones.Add(new BoneSpec { Name = name, Parent = parent, Pos = new Vector3(x, y, z) });

            private PartSpec P(string bone, PartShape shape, float x, float y, float z, float sx, float sy, float sz, ColorSlot color,
                               float ex = 0f, float ey = 0f, float ez = 0f, string name = null, bool glow = false, bool fx = false)
            {
                var p = new PartSpec
                {
                    Name = name ?? bone + "_" + shape.ToString().ToLowerInvariant() + B.Parts.Count, Bone = bone, Shape = shape,
                    Pos = new Vector3(x, y, z), Size = new Vector3(sx, sy, sz), Euler = new Vector3(ex, ey, ez), Color = color, Glow = glow, Fx = fx,
                };
                B.Parts.Add(p);
                return p;
            }

            private PartSpec P(string bone, PartShape shape, Vector3 pos, Vector3 size, Vector3 euler, ColorSlot color, string name, bool glow = false, bool fx = false) =>
                P(bone, shape, pos.X, pos.Y, pos.Z, size.X, size.Y, size.Z, color, euler.X, euler.Y, euler.Z, name, glow, fx);

            /// <summary>Viên thuốc nối 2 điểm (local theo xương): thân đuôi, cổ dài, tai dài, cánh, râu. face = hướng mặt dẹt (khi flat &lt; 1).</summary>
            private PartSpec Seg(string bone, Vector3 from, Vector3 to, float d0, ColorSlot color, string name = null, float flat = 1f, bool glow = false, bool fx = false,
                                 Vector3? face = null)
            {
                Vector3 v = to - from;
                Vector3 e = face.HasValue ? Orient(v, face.Value) : AlignY(v);
                Vector3 c = (from + to) * 0.5f;
                return P(bone, PartShape.Capsule, c.X, c.Y, c.Z, d0, v.Length() + d0 * 0.6f, d0 * flat, color, e.X, e.Y, e.Z, name, glow, fx);
            }

            /// <summary>Viên thuốc nối từ gốc xương tới điểm `to`.</summary>
            private PartSpec Link(string bone, Vector3 to, float d0, ColorSlot color, string name = null, float flat = 1f, bool glow = false, bool fx = false,
                                  Vector3? face = null) =>
                Seg(bone, Vector3.Zero, to, d0, color, name, flat, glow, fx, face);

            /// <summary>
            /// Hoa văn / mảng giáp "dán" lên mặt elip: elip dẹt nằm tiếp tuyến, mép chìm vào da, giữa nhô lên `raise`.
            /// w = bề ngang, h = bề dọc theo hướng `along` (chiếu lên mặt tiếp tuyến).
            /// </summary>
            private PartSpec Decal(Ell e, Vector3 dir, float w, float h, float raise, ColorSlot color, string name, Vector3 along, bool glow = false, bool fx = false)
            {
                Vector3 p = SurfacePoint(e, dir, out Vector3 n);
                float rc = Math.Min(e.R.X, Math.Min(e.R.Y, e.R.Z));
                float half = Math.Max(w, h) * 0.5f;
                float embed = Math.Min(rc * 0.45f, half * half / (2f * Math.Max(1e-4f, rc)));
                Vector3 c = p - n * embed;
                return P(e.Bone, PartShape.Sphere, c, new Vector3(w, 2f * (raise + embed), h), Orient(n, along), color, name, glow, fx);
            }

            /// <summary>Gai / tinh thể mọc thẳng từ mặt elip (nghiêng `lean` về sau).</summary>
            private PartSpec Spike(Ell e, Vector3 dir, float w, float h, float lean, ColorSlot color, string name, bool glow = false, bool fx = false)
            {
                Vector3 p = SurfacePoint(e, dir, out Vector3 n);
                Vector3 up = Unit(n + new Vector3(0f, 0f, -lean));
                return P(e.Bone, PartShape.Cone, p - n * (h * 0.15f), new Vector3(w, h, w * 1.2f), Orient(up, Vector3.UnitZ), color, name, glow, fx);
            }

            /// <summary>
            /// Xoay ngang cả cụm bộ phận + xương con của 1 xương (đầu phụ ngoảnh ra 2 bên) — xương vẫn không có góc xoay,
            /// chỉ vị trí xương con và vị trí / góc bộ phận được xoay quanh gốc xương `pivot`.
            /// </summary>
            private void YawGroup(string pivot, int boneStart, int partStart, float yaw)
            {
                if (Math.Abs(yaw) < 0.01f) return;
                var group = new HashSet<string> { pivot };
                for (int i = boneStart; i < B.Bones.Count; i++)
                {
                    BoneSpec b = B.Bones[i];
                    if (b.Name == pivot || b.Parent == null || !group.Contains(b.Parent)) continue;
                    group.Add(b.Name);
                    b.Pos = RotY(b.Pos, yaw);
                }
                for (int i = partStart; i < B.Parts.Count; i++)
                {
                    PartSpec p = B.Parts[i];
                    if (!group.Contains(p.Bone)) continue;
                    p.Pos = RotY(p.Pos, yaw);
                    p.Euler = Orient(RotY(RotEuler(p.Euler, Vector3.UnitY), yaw), RotY(RotEuler(p.Euler, Vector3.UnitZ), yaw));
                }
            }

            /// <summary>Đặt xong: vòng hào quang, điểm gắn hiệu ứng, chiều cao đỉnh đầu.</summary>
            public void Finish()
            {
                string head = SpeciesBones.Head;
                if (Has(VariantFeature.Halo) && _hs > 0f && B.Bone(head) != null)
                {
                    const int beads = 14;
                    float r = _hs * 0.42f, y = _skull.C.Y + _skull.R.Y + _hs * 0.16f;
                    for (int i = 0; i < beads; i++)
                    {
                        double a = i / (double)beads * Math.PI * 2;
                        P(head, PartShape.Sphere, (float)Math.Cos(a) * r, y, _skull.C.Z - _hs * 0.04f + (float)Math.Sin(a) * r * 0.9f, _hs * 0.08f, _hs * 0.05f, _hs * 0.08f,
                          ColorSlot.Glow, name: "halo" + i, glow: true, fx: true);
                    }
                }
                if (B.Bone(SpeciesBones.SocketHeadTop) == null && B.Bone(head) != null) Bone(SpeciesBones.SocketHeadTop, head, 0f, 0.26f * _headK, 0f);
                B.HeadTopY = B.Bone(SpeciesBones.SocketHeadTop) != null ? B.RestPosition(SpeciesBones.SocketHeadTop).Y : 1f;
            }

            // ================================================================ thú 4 chân (mèo, chó, hổ, cáo, gấu) — dùng chung cho thỏ, rùa, rồng

            private struct Quad
            {
                public float Upper, Lower, Paw, LegW, LegTop, BodyLen, BodyH, BodyY, BodyW;
            }

            private Quad QuadBody(float lenK, float heightK)
            {
                var q = new Quad();
                q.Upper = 0.13f * _legL * heightK;
                q.Lower = 0.12f * _legL * heightK;
                q.Paw = 0.062f * _legT;
                q.LegW = 0.11f * _legT;
                q.LegTop = q.Upper + q.Lower + q.Paw * 0.9f;
                q.BodyLen = 0.52f * lenK * (1f + _s.Slim * 0.1f) * (1f - 0.12f * _young);
                q.BodyH = 0.32f * (0.5f + _bodyW * 0.5f);
                q.BodyY = q.LegTop + q.BodyH * 0.22f;
                q.BodyW = 0.36f * _bodyW;
                float bw = q.BodyW;
                Bone(SpeciesBones.Root, null, 0f, 0f, 0f);
                Bone(SpeciesBones.Body, SpeciesBones.Root, 0f, q.BodyY, -q.BodyLen * 0.18f);
                Bone(SpeciesBones.Chest, SpeciesBones.Body, 0f, 0.03f, q.BodyLen * 0.42f);
                Bone(SpeciesBones.SocketBack, SpeciesBones.Body, 0f, q.BodyH * 0.48f, q.BodyLen * 0.12f);
                Bone(SpeciesBones.SocketChest, SpeciesBones.Chest, 0f, -q.BodyH * 0.05f, q.BodyLen * 0.28f);
                Bone(SpeciesBones.SocketBelly, SpeciesBones.Body, 0f, -q.BodyH * 0.45f, q.BodyLen * 0.1f);
                // thân: hông + ngực (cơ bắp = ngực vai to)
                _rear = new Ell(SpeciesBones.Body, Vector3.Zero, new Vector3(bw, q.BodyH, q.BodyLen * 0.78f));
                _chest = new Ell(SpeciesBones.Chest, new Vector3(0f, 0.01f, 0f),
                                 new Vector3(bw * 1.04f * (1f + 0.14f * _s.Muscle), q.BodyH * 1.06f * (1f + 0.1f * _s.Muscle), q.BodyLen * 0.64f));
                P(SpeciesBones.Body, PartShape.Sphere, _rear.C, _rear.R * 2f, Vector3.Zero, ColorSlot.Main, "body_rear");
                P(SpeciesBones.Chest, PartShape.Sphere, _chest.C, _chest.R * 2f, Vector3.Zero, ColorSlot.Main, "chest");
                if (_d.BellyTone > 0 || _def.Id == Species.Fox || _def.Id == Species.Dog)
                    P(SpeciesBones.Chest, PartShape.Sphere, 0f, -q.BodyH * 0.2f, 0.04f, bw * 0.72f, q.BodyH * 0.6f, q.BodyLen * 0.5f, ColorSlot.Second, name: "belly");
                // 4 chân: trên (vai / hông) -> dưới -> bàn chân chạm đất
                float chestY = q.BodyY + 0.03f;
                Leg(SpeciesBones.LegFL, SpeciesBones.Chest, -bw * 0.3f, q.LegTop - chestY, 0.03f, q, true);
                Leg(SpeciesBones.LegFR, SpeciesBones.Chest, bw * 0.3f, q.LegTop - chestY, 0.03f, q, true);
                Leg(SpeciesBones.LegBL, SpeciesBones.Body, -bw * 0.32f, q.LegTop - q.BodyY, -q.BodyLen * 0.14f, q, false);
                Leg(SpeciesBones.LegBR, SpeciesBones.Body, bw * 0.32f, q.LegTop - q.BodyY, -q.BodyLen * 0.14f, q, false);
                return q;
            }

            private void Leg(string leg, string parent, float x, float y, float z, Quad q, bool front)
            {
                Bone(leg, parent, x, y, z);
                Bone(SpeciesBones.Lower(leg), leg, 0f, -q.Upper, front ? 0.01f : -0.01f);
                Bone(SpeciesBones.Foot(leg), SpeciesBones.Lower(leg), 0f, -q.Lower, 0f);
                float w = q.LegW * (front ? 1f + 0.12f * _s.Muscle : 1f + 0.1f * _s.Bulk);
                P(leg, PartShape.Capsule, 0f, -q.Upper * 0.45f, 0f, w, q.Upper + w * 0.5f, w * 1.05f, ColorSlot.Main, name: leg + "_upper");
                P(SpeciesBones.Lower(leg), PartShape.Capsule, 0f, -q.Lower * 0.5f, 0f, w * 0.86f, q.Lower + w * 0.4f, w * 0.86f, ColorSlot.Main, name: leg + "_shin");
                ColorSlot paw = _d.PawsDark >= 2 || Has(VariantFeature.Panda) ? ColorSlot.Dark : _d.PawsDark == 1 ? ColorSlot.Second : ColorSlot.Main;
                P(SpeciesBones.Foot(leg), PartShape.Sphere, 0f, 0f, 0.02f, q.Paw * 2.2f, q.Paw * 1.5f, q.Paw * 2.6f, paw, name: leg + "_paw");
                if (Has(VariantFeature.MetalClaws) || _fierce > 0.45f || _def.Id == Species.Tiger || _def.Id == Species.Bear || _def.Id == Species.Dragon)
                {
                    float ck = 0.6f + 0.4f * (1f - _young);
                    for (int i = -1; i <= 1; i++)
                        P(SpeciesBones.Foot(leg), PartShape.Cone, i * q.Paw * 0.55f, -q.Paw * 0.2f, q.Paw * 1.15f, q.Paw * 0.32f * ck, q.Paw * (0.7f + 0.5f * _fierce) * ck,
                          q.Paw * 0.32f * ck, ColorSlot.Claw, 80f, 0f, 0f, leg + "_claw" + (i + 1));
                }
            }

            /// <summary>
            /// Cổ + đầu + mắt + miệng + hoa văn mặt (dùng chung thú 4 chân / thỏ / rùa / rồng); `extras` thêm tai / sừng / râu cho từng đầu.
            /// Nhiều đầu: cổ tỏa ra 2 bên, đầu phụ ngoảnh ra ngoài. Trả cỡ đầu (đường kính) của đầu thứ nhất.
            /// </summary>
            private float QuadHead(Quad q, float headSize, float neckLen, int heads, Action<string, string, float> extras)
            {
                float hs0 = headSize * _headK, firstHs = hs0;
                for (int n = 1; n <= heads; n++)
                {
                    string neck = SpeciesBones.NeckN(n), head = SpeciesBones.HeadN(n), jaw = SpeciesBones.JawN(n), sfx = n == 1 ? "" : "_" + n;
                    float side = heads == 1 ? 0f : heads == 2 ? (n == 1 ? -1f : 1f) : (n - 2);
                    bool middle = heads == 3 && n == 2;
                    float hs = hs0 * (heads == 1 ? 1f : heads == 2 ? 0.9f : middle ? 0.95f : 0.8f);
                    if (n == 1) firstHs = hs;
                    Bone(neck, SpeciesBones.Chest, side * q.BodyW * 0.3f, q.BodyH * 0.32f, q.BodyLen * 0.16f);
                    Bone(head, neck, side * hs * 0.36f, 0.14f * neckLen + 0.02f + (middle ? 0.05f : 0f), 0.07f * neckLen);
                    int boneStart = B.Bones.Count, partStart = B.Parts.Count;
                    Bone(jaw, head, 0f, -0.18f * hs, 0.26f * hs);
                    if (heads > 1) Link(neck, B.Bone(head).Pos, 0.17f * (1f + 0.3f * _fierce), ColorSlot.Main, neck + "_seg");
                    else P(neck, PartShape.Sphere, 0f, 0.03f, 0.01f, 0.2f * (1f + 0.35f * _fierce), 0.2f + 0.1f * neckLen, 0.2f, ColorSlot.Main, name: neck + "_ball");
                    var skull = new Ell(head, Vector3.Zero, new Vector3(hs * (1f + 0.05f * _fierce), hs * 0.92f, hs * 0.92f));
                    P(head, PartShape.Sphere, skull.C, skull.R * 2f, Vector3.Zero, ColorSlot.Main, head + "_skull");
                    // má phúng phính (dễ thương), mắt, mõm
                    P(head, PartShape.Sphere, -hs * 0.26f, -hs * 0.16f, hs * 0.2f, hs * 0.32f, hs * 0.26f, hs * 0.28f, ColorSlot.Second, name: head + "_cheek_l");
                    P(head, PartShape.Sphere, hs * 0.26f, -hs * 0.16f, hs * 0.2f, hs * 0.32f, hs * 0.26f, hs * 0.28f, ColorSlot.Second, name: head + "_cheek_r");
                    Face(head, hs, skull);
                    Eyes(head, sfx, hs, skull, new Vector3(0.44f, 0.12f, 0.89f));
                    Muzzle(head, jaw, hs);
                    if (n == 1)
                    {
                        Bone(SpeciesBones.SocketMouth, head, 0f, -0.14f * hs, hs * 0.56f);
                        Bone(SpeciesBones.SocketHeadTop, head, 0f, hs * 0.54f, 0f);
                        _hs = hs;
                        _skull = skull;
                    }
                    extras?.Invoke(head, sfx, hs);
                    if (side != 0f) YawGroup(head, boneStart, partStart, side * (heads == 2 ? 16f : 26f));
                }
                return firstHs;
            }

            /// <summary>2 mắt chibi đặt đúng trên mặt sọ theo hướng `dirR` (mắt phải; mắt trái đối xứng): tròng + con ngươi + 2 đốm sáng; mày cau khi đánh mạnh.</summary>
            private void Eyes(string head, string sfx, float hs, Ell skull, Vector3 dirR, float sizeK = 1f, bool allowBrows = true)
            {
                float ew, eh;
                switch (_d.EyeShape)   // mắt to kiểu chibi (dễ thương); đánh mạnh thì sắc lại
                {
                    case EyeShape.Almond: ew = 0.3f; eh = 0.24f; break;
                    case EyeShape.Sleepy: ew = 0.3f; eh = 0.16f; break;
                    case EyeShape.Puppy: ew = 0.34f; eh = 0.34f; break;
                    case EyeShape.Sharp: ew = 0.31f; eh = 0.18f; break;
                    default: ew = 0.29f; eh = 0.29f; break;
                }
                float k = (1f + 0.12f * _young) * sizeK;
                eh *= 1f - 0.22f * _fierce;
                ew *= hs * k;
                eh *= hs * k;
                bool glow = Has(VariantFeature.GlowEyes);
                bool slit = _d.EyeShape == EyeShape.Cat || _def.Id == Species.Snake || _def.Id == Species.Dragon;
                bool brows = allowBrows && (_fierce > 0.25f || (_d.EyeShape == EyeShape.Sharp && _young < 0.5f));
                for (int side = -1; side <= 1; side += 2)
                {
                    string eye = (side < 0 ? SpeciesBones.EyeL : SpeciesBones.EyeR) + sfx;
                    Vector3 p = SurfacePoint(skull, new Vector3(side * dirR.X, dirR.Y, dirR.Z), out Vector3 n);
                    Vector3 at = p - n * (ew * 0.14f);   // tròng chìm hơn nửa vào sọ, lồi ra 1 chút
                    Bone(eye, head, at.X, at.Y, at.Z);
                    Vector3 e = Facing(n, Vector3.UnitY);
                    Vector3 ex = RotEuler(e, Vector3.UnitX), ey = RotEuler(e, Vector3.UnitY), ez = RotEuler(e, Vector3.UnitZ);
                    P(eye, PartShape.Sphere, Vector3.Zero, new Vector3(ew, eh, ew * 0.5f), e, ColorSlot.Eye, eye + "_iris", glow);
                    P(eye, PartShape.Sphere, ey * (-eh * 0.04f) + ez * (ew * 0.16f), new Vector3(ew * (slit ? 0.22f : 0.56f), eh * (slit ? 0.86f : 0.62f), ew * 0.24f), e,
                      ColorSlot.Pupil, eye + "_pupil");
                    P(eye, PartShape.Sphere, ex * (-side * ew * 0.14f) + ey * (eh * 0.2f) + ez * (ew * 0.26f), new Vector3(ew * 0.3f, ew * 0.3f, ew * 0.12f), e,
                      ColorSlot.White, eye + "_shine");
                    P(eye, PartShape.Sphere, ex * (side * ew * 0.12f) + ey * (-eh * 0.2f) + ez * (ew * 0.25f), new Vector3(ew * 0.13f, ew * 0.13f, ew * 0.08f), e,
                      ColorSlot.White, eye + "_shine2");
                    if (brows)   // mày cau: trông chiến hơn
                    {
                        Vector3 be = e;
                        be.Z += -side * (12f + 22f * _fierce);
                        P(head, PartShape.Box, at + ey * (eh * 0.74f) + n * (hs * 0.02f), new Vector3(ew * 1.1f, hs * 0.05f, hs * 0.05f), be, ColorSlot.Dark,
                          head + "_brow" + (side < 0 ? "_l" : "_r"));
                    }
                }
            }

            /// <summary>Mõm + mũi + hàm dưới + nanh / lưỡi / răng thỏ theo gene Mouth (thú có lông, rồng).</summary>
            private void Muzzle(string head, string jaw, float hs)
            {
                float mw = 0.42f, mh = 0.28f, ml = 0.3f, mz = 0.42f;
                switch (_def.Id)
                {
                    case Species.Dog: ml = 0.42f; mz = 0.46f; mh = 0.3f; break;
                    case Species.Fox: mw = 0.3f; ml = 0.5f; mz = 0.5f; mh = 0.24f; break;
                    case Species.Tiger: mw = 0.5f; mh = 0.3f; break;
                    case Species.Bear: mw = 0.44f; mh = 0.32f; ml = 0.38f; mz = 0.45f; break;
                    case Species.Dragon: mw = 0.4f; ml = 0.58f; mz = 0.52f; mh = 0.28f; break;
                }
                P(head, PartShape.Sphere, 0f, -hs * 0.14f, hs * mz * 0.95f, hs * mw, hs * mh, hs * ml, ColorSlot.Second, name: head + "_muzzle");
                if (_def.Id == Species.Dragon)   // rồng: 2 lỗ mũi
                    for (int side = -1; side <= 1; side += 2)
                        P(head, PartShape.Sphere, side * hs * 0.07f, -hs * 0.04f, hs * (mz + ml * 0.44f), hs * 0.06f, hs * 0.04f, hs * 0.05f, ColorSlot.Nose,
                          name: head + "_nostril" + (side < 0 ? "_l" : "_r"));
                else
                    P(head, PartShape.Sphere, 0f, -hs * 0.06f, hs * (mz + ml * 0.48f), hs * 0.12f, hs * 0.09f, hs * 0.08f, ColorSlot.Nose, name: head + "_nose");
                P(jaw, PartShape.Sphere, 0f, 0f, hs * 0.06f, hs * mw * 0.75f, hs * 0.12f, hs * ml * 0.7f, ColorSlot.Second, name: jaw + "_chin");
                int fangs = _d.Mouth + (_fierce > 0.5f ? 1 : 0);
                if (fangs >= 1 || _def.Id == Species.Tiger || _def.Id == Species.Dragon)
                {
                    float fl = hs * (0.08f + 0.03f * Math.Min(3, fangs) + 0.04f * _fierce) * (1f - 0.35f * _young);
                    for (int side = -1; side <= 1; side += 2)
                        P(head, PartShape.Cone, side * hs * mw * 0.22f, -hs * 0.2f, hs * (mz + ml * 0.3f), hs * 0.05f, fl, hs * 0.05f, ColorSlot.White, 180f, 0f, 0f,
                          head + "_fang" + (side < 0 ? "_l" : "_r"));
                }
                if (_def.Id == Species.Rabbit)   // 2 răng cửa
                    for (int side = -1; side <= 1; side += 2)
                        P(head, PartShape.Box, side * hs * 0.035f, -hs * 0.3f, hs * (mz + ml * 0.36f), hs * 0.06f, hs * 0.09f, hs * 0.03f, ColorSlot.White,
                          name: head + "_tooth" + (side < 0 ? "_l" : "_r"));
                if (_d.Mouth == 3 || (_def.Id == Species.Dog && _d.Mouth >= 2))   // lè lưỡi
                    P(jaw, PartShape.Capsule, new Vector3(0f, -hs * 0.08f, hs * 0.22f), new Vector3(hs * 0.13f, hs * 0.2f, hs * 0.04f),
                      Orient(new Vector3(0f, -1f, 0.45f), new Vector3(0f, 0.45f, 1f)), ColorSlot.Tongue, jaw + "_tongue");
            }

            /// <summary>Hoa văn mặt (gene Face): quầng mắt / sọc trán / đốm má; gấu trúc: quầng đen; hổ: vằn trán + vằn má.</summary>
            private void Face(string head, float hs, Ell skull)
            {
                Vector3 eyeDir = new Vector3(0.44f, 0.12f, 0.89f);
                if (Has(VariantFeature.Panda) || _d.Face == 1)
                    for (int side = -1; side <= 1; side += 2)
                        Decal(skull, new Vector3(side * eyeDir.X * 1.05f, eyeDir.Y - 0.04f, eyeDir.Z), hs * (Has(VariantFeature.Panda) ? 0.36f : 0.32f), hs * 0.3f, hs * 0.008f,
                              ColorSlot.Dark, head + "_patch" + (side < 0 ? "_l" : "_r"), new Vector3(side * 0.35f, 1f, 0f));
                else if (_d.Face == 2)
                    Decal(skull, new Vector3(0f, 0.55f, 0.83f), hs * 0.1f, hs * 0.34f, hs * 0.008f, ColorSlot.Second, head + "_blaze", Vector3.UnitY);
                else if (_d.Face == 3)
                    for (int side = -1; side <= 1; side += 2)
                        Decal(skull, new Vector3(side * 0.62f, -0.2f, 0.75f), hs * 0.12f, hs * 0.1f, hs * 0.008f, ColorSlot.Accent, head + "_spot" + (side < 0 ? "_l" : "_r"),
                              Vector3.UnitY);
                if (_def.Id != Species.Tiger) return;
                // vằn trán chữ "vương" + 2 vằn má mỗi bên
                ColorSlot stripe = Has(VariantFeature.EmberMarks) ? ColorSlot.Glow : ColorSlot.Pattern;
                bool glow = stripe == ColorSlot.Glow;
                for (int i = 0; i < 3; i++)
                {
                    double el = (34 + i * 13) * Math.PI / 180.0;
                    Decal(skull, new Vector3(0f, (float)Math.Sin(el), (float)Math.Cos(el)), hs * (0.3f - i * 0.06f), hs * 0.05f, hs * 0.008f, stripe, head + "_forehead" + i,
                          Vector3.UnitY, glow, glow);
                }
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 2; i++)
                        Decal(skull, new Vector3(side * 0.9f, 0.08f - i * 0.2f, 0.3f), hs * 0.05f, hs * 0.2f, hs * 0.008f, stripe, head + "_cheek_stripe" + i + (side < 0 ? "_l" : "_r"),
                              new Vector3(0f, 0.25f, -1f), glow, glow);
            }

            /// <summary>Tai theo gene Ear (tai nhọn / tròn / cụp / có chỏm), loài ép kiểu (cáo luôn nhọn to, gấu tròn, chó phần lớn tai cụp).</summary>
            private void Ears(string head, string sfx, float hs, EarType kind, float big = 1f)
            {
                big *= 1f + 0.12f * _young;   // bé: tai to hơn chút
                for (int side = -1; side <= 1; side += 2)
                {
                    string ear = (side < 0 ? SpeciesBones.EarL : SpeciesBones.EarR) + sfx;
                    Bone(ear, head, side * hs * 0.3f, hs * 0.34f, -hs * 0.02f);
                    ColorSlot tip = _d.EarTipDark >= 2 ? ColorSlot.Dark : ColorSlot.Main;
                    switch (kind)
                    {
                        case EarType.Round:
                            P(ear, PartShape.Sphere, 0f, hs * 0.06f, 0f, hs * 0.26f * big, hs * 0.24f * big, hs * 0.12f, Has(VariantFeature.Panda) ? ColorSlot.Dark : ColorSlot.Main,
                              name: ear + "_round");
                            P(ear, PartShape.Sphere, 0f, hs * 0.05f, hs * 0.03f, hs * 0.15f * big, hs * 0.14f * big, hs * 0.06f, ColorSlot.Inner, name: ear + "_inner");
                            break;
                        case EarType.Folded when _def.Id == Species.Cat:   // mèo tai cụp: tai nhỏ gập về trước
                            P(ear, PartShape.Sphere, side * hs * 0.04f, hs * 0.04f, hs * 0.04f, hs * 0.2f * big, hs * 0.16f * big, hs * 0.1f, tip, 30f, 0f, side * 20f, ear + "_fold");
                            break;
                        case EarType.Folded:   // tai rủ 2 bên đầu (chó)
                            Link(ear, new Vector3(side * hs * 0.26f * big, -hs * 0.44f * big, hs * 0.02f), hs * 0.25f * big, tip, ear + "_flap", 0.38f,
                                 face: new Vector3(side, 0f, 0.25f));
                            break;
                        case EarType.Fin:   // tai có chỏm lông (linh miêu)
                            P(ear, PartShape.Cone, 0f, 0f, 0f, hs * 0.22f * big, hs * 0.42f * big, hs * 0.1f, ColorSlot.Main, 0f, 0f, -side * 12f, ear + "_cone");
                            P(ear, PartShape.Cone, side * hs * 0.08f, hs * 0.38f * big, 0f, hs * 0.06f, hs * 0.16f, hs * 0.05f, ColorSlot.Dark, 0f, 0f, -side * 12f, ear + "_tuft");
                            break;
                        default:   // nhọn
                            P(ear, PartShape.Cone, 0f, 0f, 0f, hs * 0.24f * big, hs * 0.4f * big * (1f + 0.15f * _s.Slim), hs * 0.11f, tip, 0f, 0f, -side * 14f, ear + "_cone");
                            P(ear, PartShape.Cone, 0f, hs * 0.02f, hs * 0.03f, hs * 0.14f * big, hs * 0.28f * big, hs * 0.05f, ColorSlot.Inner, 0f, 0f, -side * 14f, ear + "_inner");
                            break;
                    }
                }
            }

            /// <summary>Sừng (mèo Gen 1 theo gene: sừng nhỏ; rồng luôn ≥ 2 sừng ngả ra sau; kỳ lân 1 sừng).</summary>
            private void Horns(string head, float hs, bool always)
            {
                if (Has(VariantFeature.UnicornHorn))
                {
                    P(head, PartShape.Cone, 0f, hs * 0.42f, hs * 0.18f, hs * 0.13f, hs * 0.6f * (1f - 0.3f * _young), hs * 0.13f, ColorSlot.Horn, -18f, 0f, 0f, head + "_unicorn",
                      true);
                    return;
                }
                if (!_def.Horns && !always) return;
                int n = always ? Math.Max(2, _d.HornCount) : _d.HornCount;
                if (n <= 0) return;
                float baseLen = _def.Id == Species.Cat ? 0.24f : _d.Horn == HornShape.Long ? 0.5f : 0.38f;
                float len = hs * baseLen * (1f + 0.25f * _fierce) * (_stage == EvolutionStage.Ultimate ? 1.2f : 1f) * (1f - 0.4f * _young);
                float tilt = _def.Id == Species.Dragon ? -38f : _d.Horn == HornShape.Curved ? -40f : -15f;
                if (n == 1 || n == 3) P(head, PartShape.Cone, 0f, hs * 0.42f, hs * 0.08f, hs * 0.12f, len, hs * 0.12f, ColorSlot.Horn, tilt, 0f, 0f, head + "_horn_c");
                if (n >= 2)
                    for (int side = -1; side <= 1; side += 2)
                        P(head, PartShape.Cone, side * hs * 0.2f, hs * 0.38f, -hs * 0.02f, hs * 0.11f, len * 0.9f, hs * 0.11f, ColorSlot.Horn, tilt, 0f, -side * 18f,
                          head + "_horn" + (side < 0 ? "_l" : "_r"));
            }

            /// <summary>
            /// Đuôi nhiều đốt theo kiểu: xù (cáo), có chỏm, cục bông, vây, xoăn. count = số đuôi (cửu vĩ hồ = 9): xương gốc tail_0 dùng chung,
            /// mỗi đuôi là chuỗi tail_1_t, tail_2_t... xòe ra như cái quạt.
            /// </summary>
            private void Tail(Quad q, TailType kind, int count = 1, float lenK = 1f, string parent = null)
            {
                parent = parent ?? SpeciesBones.Body;
                int segs = kind == TailType.Puff ? 1 : 4;
                float seg = 0.11f * _tailL * lenK;
                float[] r;
                switch (kind)
                {
                    case TailType.Fox: r = new[] { 0.07f, 0.11f, 0.125f, 0.09f }; break;
                    case TailType.Puff: r = new[] { 0.07f }; break;
                    case TailType.Fin: r = new[] { 0.05f, 0.042f, 0.035f, 0.03f }; break;
                    default: r = new[] { 0.045f, 0.04f, 0.036f, 0.032f }; break;
                }
                bool fan = count > 1;
                if (fan) Bone(SpeciesBones.TailN(0), parent, 0f, q.BodyH * 0.12f, -q.BodyLen * 0.4f);
                string Name(int i, int t) => fan ? SpeciesBones.TailN(i + 1) + "_" + t : SpeciesBones.TailN(i);
                for (int t = 0; t < count; t++)
                {
                    float spread = fan ? (t - (count - 1) * 0.5f) / Math.Max(1f, (count - 1) * 0.5f) : 0f;   // -1..1
                    string prev = fan ? SpeciesBones.TailN(0) : parent;
                    for (int i = 0; i < segs; i++)
                    {
                        float dy = kind == TailType.Curl ? 0.055f : kind == TailType.Fox ? 0.03f : 0.02f;
                        float dz = kind == TailType.Curl ? -seg * (0.7f - i * 0.25f) : -seg;
                        if (i == 0 && !fan) Bone(Name(i, t), prev, 0f, q.BodyH * 0.12f, -q.BodyLen * 0.4f);
                        else if (i == 0) Bone(Name(i, t), prev, spread * 0.06f, 0.02f + (1f - Math.Abs(spread)) * 0.03f, -seg * 0.5f);
                        else Bone(Name(i, t), prev, spread * 0.05f, dy + (fan ? (1f - Math.Abs(spread)) * 0.015f : 0f), dz);
                        prev = Name(i, t);
                    }
                    // thân đuôi: nối từng đốt
                    for (int i = 0; i < segs; i++)
                    {
                        string bone = Name(i, t);
                        Vector3 to = i + 1 < segs ? B.Bone(Name(i + 1, t)).Pos : new Vector3(0f, 0.01f, -seg * 0.8f);
                        bool tipSeg = i == segs - 1;
                        ColorSlot col = tipSeg && kind == TailType.Fox ? ColorSlot.Second
                                      : _def.Id == Species.Tiger && i % 2 == 1 ? (Has(VariantFeature.EmberMarks) ? ColorSlot.Glow : ColorSlot.Pattern) : ColorSlot.Main;
                        if (kind == TailType.Puff) P(bone, PartShape.Sphere, 0f, 0.02f, -0.04f, 0.16f, 0.15f, 0.16f, ColorSlot.Second, name: bone + "_puff");
                        else Link(bone, to, r[Math.Min(i, r.Length - 1)] * 2f * (fan ? 0.8f : 1f), col, bone + "_seg", glow: col == ColorSlot.Glow);
                    }
                    string last = Name(segs - 1, t);
                    if (kind == TailType.Tuft) P(last, PartShape.Sphere, 0f, 0f, -seg * 0.9f, 0.1f, 0.1f, 0.12f, ColorSlot.Dark, name: last + "_tuft");
                    if (kind == TailType.Fin) P(last, PartShape.Disc, 0f, 0f, -seg, 0.22f, 0.01f, 0.18f, ColorSlot.Membrane, 0f, 0f, 90f, last + "_fin");
                    if (t == (count - 1) / 2)
                        Bone(SpeciesBones.SocketTailTip, last, 0f, 0.02f, kind == TailType.Puff ? -0.06f : -seg * 0.9f);
                    if (Has(VariantFeature.FireTail)) Flame(last, new Vector3(0f, 0.04f, -seg * 0.9f), fan ? 0.6f : 1f);
                }
            }

            /// <summary>Ngọn lửa (2 nón chồng: cam ngoài, trắng trong) — đuôi lửa, bờm lửa.</summary>
            private void Flame(string bone, Vector3 at, float k)
            {
                P(bone, PartShape.Cone, at.X, at.Y, at.Z, 0.14f * k, 0.26f * k, 0.14f * k, ColorSlot.Glow, -20f, 0f, 0f, bone + "_flame", true, true);
                P(bone, PartShape.Cone, at.X, at.Y + 0.01f, at.Z + 0.01f, 0.08f * k, 0.18f * k, 0.08f * k, ColorSlot.White, -20f, 0f, 0f, bone + "_flame_core", true, true);
            }

            /// <summary>Vằn quấn quanh thân tại vị trí z (tính theo gốc root): vòng elip to hơn mặt cắt thân 1 chút nên lộ ra thành dải.</summary>
            private void BodyRing(float rootZ, float thick, ColorSlot color, string name, bool glow)
            {
                Vector3 oR = B.RestPosition(_rear.Bone), oC = B.RestPosition(_chest.Bone);
                float fr = Section(_rear, rootZ - oR.Z), fc = Section(_chest, rootZ - oC.Z);
                if (fr <= 0f && fc <= 0f) return;
                float top = float.MinValue, bot = float.MaxValue, rx = 0f;
                if (fr > 0f)
                {
                    top = Math.Max(top, oR.Y + _rear.C.Y + fr * _rear.R.Y);
                    bot = Math.Min(bot, oR.Y + _rear.C.Y - fr * _rear.R.Y);
                    rx = Math.Max(rx, fr * _rear.R.X);
                }
                if (fc > 0f)
                {
                    top = Math.Max(top, oC.Y + _chest.C.Y + fc * _chest.R.Y);
                    bot = Math.Min(bot, oC.Y + _chest.C.Y - fc * _chest.R.Y);
                    rx = Math.Max(rx, fc * _chest.R.X);
                }
                bool useChest = fc * _chest.R.Y > fr * _rear.R.Y;
                Vector3 o = useChest ? oC : oR;
                const float grow = 1.04f;
                P(useChest ? _chest.Bone : _rear.Bone, PartShape.Sphere, 0f, (top + bot) * 0.5f - o.Y, rootZ - o.Z, 2f * rx * grow + 0.006f, (top - bot) * grow + 0.006f, thick, color,
                  name: name, glow: glow, fx: glow);
            }

            /// <summary>Hoa văn + nét biến thể bám trên thân (vằn, đốm, than hồng, sét, băng, sao, giáp vai / lưng, bờm, khói).</summary>
            private void Coat(Quad q)
            {
                float bw = q.BodyW;
                bool stripes = _d.Pattern == FurPattern.Stripes || _def.Id == Species.Tiger;
                bool ember = Has(VariantFeature.EmberMarks);
                if (stripes)   // vằn quấn thân đều từ hông tới vai (hệ Lửa: vằn than hồng phát sáng)
                {
                    float z0 = B.RestPosition(_rear.Bone).Z - _rear.R.Z, z1 = B.RestPosition(_chest.Bone).Z + _chest.R.Z;
                    int n = _def.Id == Species.Tiger ? 6 : 5;
                    for (int i = 0; i < n; i++)
                        BodyRing(z0 + (z1 - z0) * (0.14f + 0.64f * i / (n - 1f)), q.BodyLen * 0.05f, ember ? ColorSlot.Glow : ColorSlot.Pattern, "stripe" + i, ember);
                }
                else if (_d.Pattern == FurPattern.Spots)
                {
                    Vector3[] dirs = { new Vector3(-0.5f, 0.85f, -0.2f), new Vector3(0.45f, 0.8f, 0.3f), new Vector3(0f, 1f, -0.55f), new Vector3(0.5f, 0.8f, 0.1f), new Vector3(-0.45f, 0.85f, 0.3f) };
                    for (int i = 0; i < dirs.Length; i++)
                        Decal(i < 3 ? _rear : _chest, dirs[i], q.BodyH * 0.26f, q.BodyH * 0.22f, 0.004f, ColorSlot.Pattern, "spot" + i, Vector3.UnitZ);
                }
                if (ember && !stripes)   // vằn than hồng trên lưng
                {
                    Decal(_rear, new Vector3(0f, 1f, -0.35f), bw * 0.55f, q.BodyLen * 0.07f, 0.006f, ColorSlot.Glow, "ember0", Vector3.UnitZ, true, true);
                    Decal(_rear, new Vector3(0f, 1f, 0.05f), bw * 0.6f, q.BodyLen * 0.07f, 0.006f, ColorSlot.Glow, "ember1", Vector3.UnitZ, true, true);
                    Decal(_chest, new Vector3(0f, 1f, -0.1f), bw * 0.55f, q.BodyLen * 0.07f, 0.006f, ColorSlot.Glow, "ember2", Vector3.UnitZ, true, true);
                }
                if (Has(VariantFeature.LightningMarks))   // tia sét chữ chi dọc lưng
                {
                    Decal(_rear, new Vector3(0f, 1f, -0.3f), bw * 0.09f, q.BodyLen * 0.24f, 0.006f, ColorSlot.Glow, "bolt0", new Vector3(0.7f, 0f, 1f), true, true);
                    Decal(_rear, new Vector3(0f, 1f, 0.12f), bw * 0.09f, q.BodyLen * 0.24f, 0.006f, ColorSlot.Glow, "bolt1", new Vector3(-0.7f, 0f, 1f), true, true);
                    Decal(_chest, new Vector3(0f, 1f, 0.05f), bw * 0.09f, q.BodyLen * 0.24f, 0.006f, ColorSlot.Glow, "bolt2", new Vector3(0.7f, 0f, 1f), true, true);
                }
                if (Has(VariantFeature.FrostCoat))   // tinh thể băng trên vai
                    for (int i = 0; i < 3; i++)
                        Spike(_chest, new Vector3((i - 1) * 0.4f, 1f, 0.05f), 0.06f, 0.14f - Math.Abs(i - 1) * 0.04f, 0.15f, ColorSlot.Glow, "frost" + i, true, true);
                if (Has(VariantFeature.StarGlow))   // đốm sao lấp lánh
                {
                    Vector3[] dirs = { new Vector3(-0.4f, 1f, -0.4f), new Vector3(0.35f, 1f, -0.05f), new Vector3(-0.2f, 1f, 0.35f), new Vector3(0.45f, 0.9f, 0.1f), new Vector3(-0.4f, 0.9f, 0.2f) };
                    for (int i = 0; i < dirs.Length; i++)
                        Decal(i < 3 ? _rear : _chest, dirs[i], 0.045f, 0.045f, 0.012f, ColorSlot.Glow, "star" + i, Vector3.UnitZ, true, true);
                }
                if (Has(VariantFeature.MetalPlates) || _s.Bulk > 0.45f)   // giáp vai (thép / dáng lì đòn); thép có thêm giáp lưng
                {
                    ColorSlot plate = Has(VariantFeature.MetalPlates) ? ColorSlot.Horn : ColorSlot.Dark;   // lì đòn tự nhiên: mảng da / lông dày sẫm màu
                    for (int side = -1; side <= 1; side += 2)
                        Decal(_chest, new Vector3(side * 0.8f, 0.5f, 0.2f), bw * 0.46f, q.BodyH * 0.5f, 0.028f, plate, "shoulder_plate" + (side < 0 ? "_l" : "_r"), Vector3.UnitY);
                    if (Has(VariantFeature.MetalPlates))
                        Decal(_rear, new Vector3(0f, 1f, -0.1f), bw * 0.55f, q.BodyLen * 0.4f, 0.022f, plate, "back_plate", Vector3.UnitZ);
                }
                if (Has(VariantFeature.Mane) || Has(VariantFeature.FlameMane) || (_def.Id == Species.Tiger && _fierce > 0.5f))
                {
                    bool fire = Has(VariantFeature.FlameMane);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (float)(i / 7.0 * Math.PI * 2);
                        P(SpeciesBones.Neck, fire ? PartShape.Cone : PartShape.Sphere, (float)Math.Cos(a) * 0.13f, 0.06f + (float)Math.Sin(a) * 0.1f, -0.03f,
                          fire ? 0.1f : 0.12f, fire ? 0.2f : 0.12f, 0.1f, fire ? ColorSlot.Glow : ColorSlot.Second, fire ? -30f : 0f, 0f, (float)(-Math.Cos(a) * 40),
                          "mane" + i, fire, fire);
                    }
                }
                if (Has(VariantFeature.ShadowWisps))
                    for (int i = 0; i < 3; i++)
                        P(SpeciesBones.SocketBack, PartShape.Sphere, (i - 1) * 0.12f, 0.08f + i * 0.04f, (i - 1) * 0.06f, 0.08f, 0.08f, 0.08f, ColorSlot.Glow,
                          name: "wisp" + i, glow: true, fx: true);
            }

            // ---------------------------------------------------------------- loài 4 chân

            public void Quadruped()
            {
                Species id = _def.Id;
                float lenK = id == Species.Tiger ? 1.15f : id == Species.Bear ? 1.05f : id == Species.Fox ? 1.05f : 1f;
                float hK = id == Species.Bear ? 0.85f : id == Species.Fox ? 1.05f : 1f;
                Quad q = QuadBody(lenK, hK);
                float headSize = id == Species.Bear ? 0.52f : id == Species.Fox ? 0.46f : 0.5f;
                EarType ear = id == Species.Fox ? EarType.Pointed : id == Species.Bear || id == Species.Tiger ? EarType.Round
                            : id == Species.Dog ? (_d.Ear == EarType.Pointed ? EarType.Pointed : EarType.Folded) : _d.Ear;
                float earBig = id == Species.Fox ? 1.25f : id == Species.Tiger ? 0.8f : id == Species.Dog ? 1.1f : 1f;
                QuadHead(q, headSize, 1f, B.Heads, (head, sfx, hs) =>
                {
                    Ears(head, sfx, hs, ear, earBig);
                    Horns(head, hs, false);
                });
                TailType tail = id == Species.Fox ? TailType.Fox : id == Species.Bear ? TailType.Puff
                              : id == Species.Tiger ? TailType.Tuft : id == Species.Dog && _d.Tail == TailType.Fin ? TailType.Curl : _d.Tail;
                Tail(q, tail, Has(VariantFeature.NineTails) ? 9 : 1, id == Species.Tiger ? 1.3f : 1f);
                Coat(q);
            }

            public void Rabbit()
            {
                Quad q = QuadBody(0.85f, 0.85f);
                // chân sau to (đùi thỏ)
                for (int side = -1; side <= 1; side += 2)
                    P(side < 0 ? SpeciesBones.LegBL : SpeciesBones.LegBR, PartShape.Sphere, side * 0.02f, -0.02f, 0.02f, 0.17f * _legT, 0.2f, 0.24f, ColorSlot.Main,
                      name: "thigh" + (side < 0 ? "_l" : "_r"));
                QuadHead(q, 0.5f, 0.8f, B.Heads, (head, sfx, hs) =>
                {
                    RabbitEars(head, sfx, hs);
                    Horns(head, hs, false);
                });
                Tail(q, TailType.Puff);
                Coat(q);
            }

            /// <summary>Tai thỏ dài: dựng đứng (mặt hồng hướng trước) / rủ 2 bên đầu (gene tai cụp) / ngắn (gene tai tròn).</summary>
            private void RabbitEars(string head, string sfx, float hs)
            {
                bool lop = _d.Ear == EarType.Folded, shortEar = _d.Ear == EarType.Round;
                float yk = 1f + 0.12f * _young;
                for (int side = -1; side <= 1; side += 2)
                {
                    string ear = (side < 0 ? SpeciesBones.EarL : SpeciesBones.EarR) + sfx;
                    Vector3 at = lop ? new Vector3(side * hs * 0.3f, hs * 0.32f, -hs * 0.02f) : new Vector3(side * hs * 0.15f, hs * 0.38f, -hs * 0.04f);
                    Bone(ear, head, at.X, at.Y, at.Z);
                    float l = hs * (shortEar ? 0.4f : 0.66f) * yk;
                    Vector3 to = lop ? new Vector3(side * hs * 0.34f, -hs * 0.78f * yk, hs * 0.06f) : new Vector3(side * l * 0.16f, l, -l * 0.1f);
                    Bone(ear + "_tip", ear, to.X, to.Y, to.Z);
                    Vector3 face = lop ? new Vector3(side, 0f, 0.3f) : new Vector3(0f, 0.1f, 1f);
                    float w = hs * (lop ? 0.28f : 0.24f);
                    Link(ear, to, w, ColorSlot.Main, ear + "_outer", 0.36f, face: face);
                    if (lop) continue;
                    PartSpec inner = Link(ear, to * 0.9f, w * 0.55f, ColorSlot.Inner, ear + "_inner", 0.3f, face: face);
                    inner.Pos += RotEuler(inner.Euler, Vector3.UnitZ) * (w * 0.14f);   // mặt hồng nhô ra phía trước
                }
            }

            public void Turtle()
            {
                Quad q = QuadBody(1f, 0.55f);
                float bw = q.BodyW * 1.15f;
                // mai: vòm + mảnh mai (gene tai nhọn = có gai mai)
                Bone(SpeciesBones.Shell, SpeciesBones.Body, 0f, q.BodyH * 0.18f, q.BodyLen * 0.22f);
                var dome = new Ell(SpeciesBones.Shell, new Vector3(0f, 0.02f, 0f), new Vector3(bw * 1.5f, q.BodyH * 1.25f, q.BodyLen * 1.35f));
                P(SpeciesBones.Shell, PartShape.Sphere, dome.C, dome.R * 2f, Vector3.Zero, ColorSlot.Shell, "shell_dome", Has(VariantFeature.CrystalShell));
                P(SpeciesBones.Shell, PartShape.Sphere, 0f, -q.BodyH * 0.32f, 0f, bw * 1.35f, q.BodyH * 0.35f, q.BodyLen * 1.2f, ColorSlot.Second, name: "shell_belly");
                bool lava = Has(VariantFeature.LavaShell), crystal = Has(VariantFeature.CrystalShell);
                Vector3[] scutes = { new Vector3(0f, 1f, 0f), new Vector3(-0.5f, 0.8f, 0.45f), new Vector3(0.5f, 0.8f, 0.45f), new Vector3(-0.5f, 0.8f, -0.45f), new Vector3(0.5f, 0.8f, -0.45f) };
                for (int i = 0; i < scutes.Length; i++)
                {
                    Decal(dome, scutes[i], bw * 0.42f, bw * 0.42f, 0.008f, lava ? ColorSlot.Glow : ColorSlot.Dark, "scute" + i, Vector3.UnitZ, lava || crystal, lava);
                    if (_d.Ear == EarType.Pointed || Has(VariantFeature.MetalPlates))
                        Spike(dome, scutes[i], 0.06f, 0.1f, 0.2f, ColorSlot.Horn, "shell_spike" + i);
                }
                QuadHead(q, 0.42f, 1.3f, 1, null);
                Tail(q, TailType.Fin, 1, 0.35f);
                if (Has(VariantFeature.WaterFins))
                    for (int side = -1; side <= 1; side += 2)
                        P(side < 0 ? SpeciesBones.LegFL : SpeciesBones.LegFR, PartShape.Disc, side * 0.05f, -0.05f, 0.02f, 0.24f, 0.01f, 0.12f, ColorSlot.Membrane, 0f, side * 20f, 0f,
                          "flipper" + (side < 0 ? "_l" : "_r"));
                if (Has(VariantFeature.StarGlow))
                    for (int i = 0; i < 5; i++)
                        Decal(dome, new Vector3((i % 3 - 1) * 0.6f, 1f, (i - 2) * 0.3f), 0.045f, 0.045f, 0.012f, ColorSlot.Glow, "star" + i, Vector3.UnitZ, true, true);
                if (Has(VariantFeature.ShadowWisps))
                    for (int i = 0; i < 3; i++)
                        P(SpeciesBones.Shell, PartShape.Sphere, (i - 1) * 0.12f, dome.R.Y + 0.08f + i * 0.04f, (i - 1) * 0.06f, 0.08f, 0.08f, 0.08f, ColorSlot.Glow,
                          name: "wisp" + i, glow: true, fx: true);
            }

            public void Dragon()
            {
                Quad q = QuadBody(1.2f, 1.05f);
                QuadHead(q, 0.48f, 1.6f, B.Heads, (head, sfx, hs) =>
                {
                    DragonFins(head, sfx, hs);
                    Horns(head, hs, true);
                    if (Has(VariantFeature.Whiskers)) Whiskers(head, hs);
                });
                Tail(q, TailType.Fin, 1, 1.6f);
                // gai lưng mọc từ mặt da
                Spike(_rear, new Vector3(0f, 1f, -0.55f), 0.07f, 0.11f + 0.04f * _fierce, 0.35f, ColorSlot.Accent, "spike0");
                Spike(_rear, new Vector3(0f, 1f, -0.15f), 0.08f, 0.13f + 0.04f * _fierce, 0.35f, ColorSlot.Accent, "spike1");
                Spike(_rear, new Vector3(0f, 1f, 0.25f), 0.08f, 0.13f + 0.04f * _fierce, 0.35f, ColorSlot.Accent, "spike2");
                Spike(_chest, new Vector3(0f, 1f, 0.15f), 0.07f, 0.11f + 0.04f * _fierce, 0.35f, ColorSlot.Accent, "spike3");
                DragonWings(q);
                Coat(q);
            }

            /// <summary>Vây tai rồng: màng dẹt ngả ra sau + 1 gân.</summary>
            private void DragonFins(string head, string sfx, float hs)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    string ear = (side < 0 ? SpeciesBones.EarL : SpeciesBones.EarR) + sfx;
                    Bone(ear, head, side * hs * 0.36f, hs * 0.16f, -hs * 0.1f);
                    Vector3 dir = Unit(new Vector3(side * 0.55f, 0.45f, -0.7f));
                    float l = hs * 0.5f * (1f + 0.1f * _young);
                    P(ear, PartShape.Sphere, dir * (l * 0.45f), new Vector3(hs * 0.26f, l, hs * 0.05f), Orient(dir, new Vector3(side, 0.2f, 0.3f)), ColorSlot.Membrane, ear + "_fin");
                    Link(ear, dir * (l * 0.92f), hs * 0.05f, ColorSlot.Accent, ear + "_rib");
                }
            }

            /// <summary>Râu rồng (kiểu rồng phương Đông): 2 đoạn cong từ 2 bên mõm ra sau.</summary>
            private void Whiskers(string head, float hs)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var a = new Vector3(side * hs * 0.16f, -hs * 0.1f, hs * 0.66f);
                    var b = new Vector3(side * hs * 0.5f, -hs * 0.3f, hs * 0.6f);
                    var c = new Vector3(side * hs * 0.64f, -hs * 0.64f, hs * 0.44f);
                    string s = side < 0 ? "_l" : "_r";
                    Seg(head, a, b, hs * 0.036f, ColorSlot.Accent, head + "_whisker" + s);
                    Seg(head, b, c, hs * 0.03f, ColorSlot.Accent, head + "_whisker_end" + s);
                }
            }

            /// <summary>Cánh rồng: cánh tay vai -> cổ tay (xương cánh / chóp cánh), 3 ngón xoè, màng căng giữa các ngón (mép sau lượn sóng).</summary>
            private void DragonWings(Quad q)
            {
                float span = (0.36f + 0.06f * _d.Wing) * (1f + 0.3f * (1f - _young));
                bool flame = Has(VariantFeature.FlameWings);
                for (int side = -1; side <= 1; side += 2)
                {
                    string wing = side < 0 ? SpeciesBones.WingL : SpeciesBones.WingR, tip = SpeciesBones.Tip(wing);
                    Bone(wing, SpeciesBones.Chest, side * q.BodyW * 0.32f, q.BodyH * 0.42f, -0.04f);
                    var wrist = new Vector3(side * span * 0.42f, span * 0.5f, -span * 0.16f);
                    Bone(tip, wing, wrist.X, wrist.Y, wrist.Z);
                    Link(wing, wrist, 0.055f, ColorSlot.Main, wing + "_arm");
                    Vector3[] fingers =
                    {
                        new Vector3(side * span * 0.5f, -span * 0.1f, -span * 0.22f),
                        new Vector3(side * span * 0.28f, -span * 0.42f, -span * 0.36f),
                        new Vector3(side * span * 0.04f, -span * 0.6f, -span * 0.4f),
                    };
                    for (int f = 0; f < fingers.Length; f++) Link(tip, fingers[f], 0.026f, ColorSlot.Dark, tip + "_finger" + f);
                    // màng giữa các ngón + giữa ngón trong và sườn
                    var flank = new Vector3(-wrist.X * 0.85f, -wrist.Y - q.BodyH * 0.15f, -wrist.Z - 0.08f);
                    Vector3[] edge = { fingers[0], fingers[1], fingers[2], flank };
                    for (int i = 0; i < 3; i++) Membrane(tip, edge[i], edge[i + 1], tip + "_membrane" + i, flame);
                    P(tip, PartShape.Cone, Vector3.Zero, new Vector3(0.035f, 0.08f, 0.035f), Orient(new Vector3(side * 0.3f, 1f, 0.4f), Vector3.UnitZ), ColorSlot.Claw, tip + "_claw");
                }
            }

            /// <summary>1 mảnh màng cánh trong tam giác (gốc xương, a, b): elip dẹt nằm trong mặt tam giác, phình ra quá cạnh ab thành mép lượn.</summary>
            private void Membrane(string bone, Vector3 a, Vector3 b, string name, bool glow)
            {
                Vector3 axis = (a + b) * 0.5f;
                Vector3 n = Unit(Vector3.Cross(a, b));
                float len = axis.Length();
                P(bone, PartShape.Sphere, axis * 0.6f, new Vector3((b - a).Length() * 0.6f, len * 0.9f, 0.012f), Orient(axis, n), ColorSlot.Membrane, name, glow, glow);
            }
        }
    }
}
