using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Mặt chảy quanh sân: không có, dung nham, biển mây (shader PawAI/ArenaFlow).</summary>
    public enum TowerFlowKind : byte { None = 0, Lava = 1, Clouds = 2 }

    /// <summary>Đề bài dựng 1 sân đấu tháp. Vị trí theo khung sân: x phải, z vào trong, tâm sân = gốc.</summary>
    public sealed class TowerArenaSpec
    {
        /// <summary>
        /// Chủ đề 0..9 (cùng thứ tự TowerBook.Themes) và số tầng 1..100 (đổi chỗ vật cảnh cho mỗi tầng 1 khác).
        /// <see cref="DuelCourt.Theme"/> = sân 1vs1, khi đó Floor là buổi (<see cref="CourtLight"/>).
        /// </summary>
        public int Theme, Floor = 1;
        public bool Boss;
        public bool IsCourt => Theme == DuelCourt.Theme;
        /// <summary>Sân 1vs1: màu ô giữa cờ hội bên trái cổng (hệ của bé mình) và bên phải (hệ đối thủ).</summary>
        public Vector4 FlagMine = ArenaKit.C("#C8332A"), FlagFoe = ArenaKit.C("#2F66A8");
        /// <summary>Bán kính bãi đánh (m): trong vòng này mặt sân phẳng, chỉ có đồ của luật bãi.</summary>
        public float Radius = 5.2f;
        /// <summary>Góc (rad, 0 = +X, π/2 = +Z) đặt cổng lên tầng: thẳng hướng camera nhìn lúc vào trận.</summary>
        public float GateAngle = Pi * 0.5f;
        /// <summary>Đồ cố định của luật bãi: cột pha lê (x, z, bán kính), vũng lầy (x, z, bán kính), cột đèn (x, z, bán kính sáng).</summary>
        public readonly List<Vector3> Pillars = new List<Vector3>(), Pools = new List<Vector3>(), Lamps = new List<Vector3>();
    }

    /// <summary>Chỗ hắt sáng nướng vào đỉnh lưới: nguồn A / B của chủ đề.</summary>
    public readonly struct ArenaGlow
    {
        public readonly Vector3 Pos;
        public readonly float Radius, A, B;

        public ArenaGlow(Vector3 pos, float radius, float a, float b)
        {
            Pos = pos;
            Radius = radius;
            A = a;
            B = b;
        }
    }

    /// <summary>Sân đấu tháp đã dựng (C# thuần): Unity chỉ việc đổi ra Mesh (TowerArena).</summary>
    public sealed class TowerArenaScene
    {
        public const int SectorCount = 8;

        public TowerArenaSpec Spec;

        /// <summary>Mặt sân, viền, đất đá quanh sân (nhận bóng, không đổ bóng).</summary>
        public readonly MeshData Ground = new MeshData("TowerGround");

        /// <summary>Vật thấp sát viền + đồ của luật bãi (luôn hiện, đổ bóng) và cỏ / hoa thấp (không đổ bóng).</summary>
        public readonly MeshData Low = new MeshData("TowerLow"), Plants = new MeshData("TowerPlants");

        /// <summary>Vật cao chia 8 cung 45° quanh sân: cung nằm giữa camera và bãi thì ẩn để không che bé.</summary>
        public readonly MeshData[] Sectors = new MeshData[SectorCount];

        /// <summary>Vật xa (bóng núi, tháp, cây lớn): chỉ thấy rõ ở góc máy thấp lúc ra trận / thắng.</summary>
        public readonly MeshData Far = new MeshData("TowerFar");

        /// <summary>Mặt nước (shader nước của vườn), mặt chảy tự sáng, và vũng lầy trên sân. Rỗng = không có.</summary>
        public readonly MeshData Water = new MeshData("TowerWater"), Flow = new MeshData("TowerFlow");
        public TowerFlowKind FlowKind;

        /// <summary>Cổng lên tầng: khung đá (vẽ như vật cảnh) và màng năng lượng trong cổng (UV0 0..1).</summary>
        public readonly MeshData Gate = new MeshData("TowerGate"), GateDoor = new MeshData("TowerGateDoor");
        public Vector3 GatePos;
        public float GateAngle;

        /// <summary>Ấn sáng trên mặt sân (ArenaFlow kiểu 4: mạch sáng chạy dọc nét, bừng lên khi ra chiêu / thắng).</summary>
        public readonly MeshData Runes = new MeshData("TowerRunes");

        /// <summary>Thẻ cộng sáng luôn quay về camera (ArenaFlow kiểu 3): lửa, quầng đèn, cột sáng, tia chớp. Rỗng = không có.</summary>
        public readonly MeshData Cards = new MeshData("TowerCards");

        /// <summary>Thác nước / dung nham / nhựa độc / cát đổ quanh sân (ArenaFlow kiểu 5; màu ở TowerSpire.FallColors). Rỗng = không có.</summary>
        public readonly MeshData Falls = new MeshData("TowerFalls");

        /// <summary>Chỗ có lửa (chậu lửa, đèn): vị trí ngọn lửa, W = cỡ. Hiệu ứng trong trận bắn thêm tàn lửa từ đây.</summary>
        public readonly List<Vector4> Flames = new List<Vector4>();

        /// <summary>Vật quay (cánh cối xay gió): gốc lưới = trục, đặt ở <see cref="SpinPos"/>, xoay mặt <see cref="SpinYaw"/> độ. Rỗng = không có.</summary>
        public readonly MeshData Spin = new MeshData("TowerSpin");
        public Vector3 SpinPos;
        public float SpinYaw;

        /// <summary>Đầu cột thu lôi, đèn bão... (chủ đề sấm): chỗ tia điện nhảy tới.</summary>
        public readonly List<Vector3> Sparks = new List<Vector3>();

        /// <summary>Mặt nước / mặt chảy cao bao nhiêu (hạt bong bóng, tàn lửa mọc từ đây).</summary>
        public float SurfaceY;

        /// <summary>Sân 1vs1: trống hội (1 lưới, đặt ở mỗi chỗ trong DrumAt: xyz + góc xoay độ; nảy theo nhịp đếm) và thú nhỏ ngồi xem.</summary>
        public readonly MeshData Drum = new MeshData("CourtDrum");
        public readonly List<Vector4> DrumAt = new List<Vector4>();
        public readonly List<CourtGuest> Guests = new List<CourtGuest>();

        /// <summary>Sân 1vs1: ô vải giữa các lá cờ hội, tô theo hệ 2 bên (<see cref="Dye"/>).</summary>
        public readonly List<CourtCloth> Cloths = new List<CourtCloth>();

        /// <summary>Tô ô giữa cờ hội: `mine` = cờ bên bé mình, `foe` = cờ bên đối thủ. Gọi lại được, nên sân dựng sẵn từ lúc mở sảnh dùng được cho mọi đối thủ.</summary>
        public void Dye(Vector4 mine, Vector4 foe)
        {
            foreach (CourtCloth c in Cloths)
                for (int i = 0; i < c.At.Count; i++)
                    c.Mesh.Col[c.At[i]] = Pal.WithA(Pal.Mul(c.Mine ? mine : foe, c.Shade[i]), c.Mesh.Col[c.At[i]].W);
        }

        public static int SectorOf(float x, float z)
        {
            float a = (float)Math.Atan2(z, x);
            if (a < 0f) a += 2f * Pi;
            return Math.Min(SectorCount - 1, (int)(a / (2f * Pi) * SectorCount));
        }

        public IEnumerable<MeshData> All()
        {
            yield return Ground;
            yield return Low;
            yield return Plants;
            foreach (MeshData s in Sectors) yield return s;
            yield return Far;
            yield return Water;
            yield return Flow;
            yield return Gate;
            yield return GateDoor;
            yield return Drum;
            yield return Spin;
            yield return Runes;
            yield return Cards;
            yield return Falls;
        }

        public int VertexCount
        {
            get
            {
                int n = 0;
                foreach (MeshData m in All()) n += m.VertexCount;
                return n;
            }
        }

        public int TriangleCount
        {
            get
            {
                int n = 0;
                foreach (MeshData m in All()) n += m.TriangleCount;
                return n;
            }
        }
    }

    /// <summary>
    /// Sân đấu Leo tháp theo 10 nhóm tầng (22/12, Dat: "Cảnh trong trận leo tháp cũng phải đẹp"; C# thuần, tất định theo chủ đề + số tầng).
    ///  * Mọi tầng là 1 sân đá tròn của tháp: phiến lát 3 vòng, ấn phát sáng ở giữa (biểu tượng của chủ đề), viền đá, vòng sáng báo mép bãi,
    ///    cổng lên tầng ở phía xa. Quanh sân mỗi nhóm tầng 1 cảnh: rừng nấm phát sáng, hồ sương, đồi cỏ gió, hang pha lê, hồ dung nham,
    ///    đầm lầy, đồng tuyết, phế tích sa mạc, sân thành cổ, đỉnh tháp trên biển mây.
    ///  * Camera nhìn chéo từ trên xuống nên mặt sân chiếm quá nửa màn: đầu tư vào phiến đá + ấn; vật cảnh trong 7,5 m cao dưới 1,6 m,
    ///    cao hơn thì nằm trong 8 cung (cung phía camera tự ẩn).
    ///  * Ánh sáng riêng của chủ đề (nấm, pha lê, dung nham, đèn) nướng sẵn vào đỉnh lưới: không cần đèn điểm, máy tầm trung chạy êm.
    /// </summary>
    public static partial class TowerArenaScenery
    {
        public const int Themes = 10;

        /// <summary>Viền đá: mép trong, mép ngoài; đất quanh bắt đầu từ mép ngoài.</summary>
        public const float CurbIn = 5.36f, CurbOut = 6.04f, CurbTop = 0.17f;

        /// <summary>Cổng cách tâm sân (m).</summary>
        public const float GateDistance = 7.9f;

        public static TowerArenaScene Build(TowerArenaSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            var b = new Builder(spec);
            return b.Run();
        }

        /// <summary>Màu + chất đá của sân theo chủ đề.</summary>
        internal sealed class Style
        {
            public Vector4 StoneA, StoneB, Medal, Joint, Curb, Cover, Wall;

            /// <summary>Phiến xen kẽ của vòng giữa, viên viền xen kẽ (1 trong 3), vòng kim loại khảm giữa 2 vòng phiến. null = không có.</summary>
            public Vector4? Alt, CurbAlt, Metal;
            public float Cover0, Gloss = 0.12f, JointGlow, Inlay = 1f, Uneven = 0.012f, Missing;
        }

        internal static Style StyleOf(int theme)
        {
            switch (theme)
            {
                case 0: return new Style { Alt = C("#4C6A78"), StoneA = C("#6E6790"), StoneB = C("#575078"), Medal = C("#4A4470"), Joint = C("#24402F"), Curb = C("#7C739C"), Cover = C("#3F7A4C"), Wall = C("#4A4366"), Cover0 = 0.42f, Missing = 0.06f };
                case 1: return new Style { Alt = C("#7F9A9A"), CurbAlt = C("#5F8390"), StoneA = C("#8295A0"), StoneB = C("#657F8C"), Medal = C("#3F5F72"), Joint = C("#1F3A44"), Curb = C("#93A8B0"), Cover = C("#4B7F62"), Wall = C("#4F6A70"), Cover0 = 0.26f, Gloss = 0.5f, Missing = 0.04f };
                case 2: return new Style { Alt = C("#C4B48C"), CurbAlt = C("#A9A48A"), StoneA = C("#B9B69E"), StoneB = C("#A29F88"), Medal = C("#8E9C86"), Joint = C("#567A36"), Curb = C("#C2BEA6"), Cover = C("#6C9A42"), Wall = C("#8A8872"), Cover0 = 0.3f, Missing = 0.1f };
                case 3: return new Style { Alt = C("#3E4E92"), Metal = C("#B98CFF"), StoneA = C("#5B4A8E"), StoneB = C("#493A78"), Medal = C("#3B2D6B"), Joint = C("#1C1238"), Curb = C("#6C5AA3"), Cover = C("#7A5FC0"), Wall = C("#382A63"), Cover0 = 0.08f, Gloss = 0.55f, JointGlow = 0.1f };
                case 4: return new Style { Alt = C("#5E3A2E"), Metal = C("#9A6034"), StoneA = C("#54433F"), StoneB = C("#443532"), Medal = C("#382A29"), Joint = C("#5A1C08"), Curb = C("#5F4A44"), Cover = C("#2A2020"), Wall = C("#3A2A28"), Cover0 = 0.12f, JointGlow = 0.85f, Uneven = 0.02f };
                case 5: return new Style { Alt = C("#5A6A52"), CurbAlt = C("#5F6B50"), StoneA = C("#827868"), StoneB = C("#6A6152"), Medal = C("#45524A"), Joint = C("#232B1A"), Curb = C("#8A7F6B"), Cover = C("#56742F"), Wall = C("#4A4536"), Cover0 = 0.24f, Gloss = 0.4f, Uneven = 0.018f, Missing = 0.08f };
                case 6: return new Style { Alt = C("#7FA6CF"), Metal = C("#D8E4EE"), StoneA = C("#A9C3D9"), StoneB = C("#8FAEC9"), Medal = C("#7F9FC0"), Joint = C("#D9E8F4"), Curb = C("#B5CCDF"), Cover = C("#F1F7FD"), Wall = C("#7F9AB5"), Cover0 = 0.36f, Gloss = 0.75f };
                case 7: return new Style { Alt = C("#B0593A"), CurbAlt = C("#2F8F88"), Metal = C("#E8B04A"), StoneA = C("#D3A870"), StoneB = C("#C08C58"), Medal = C("#24706E"), Joint = C("#8E6238"), Curb = C("#DDB683"), Cover = C("#E8C893"), Wall = C("#AE8655"), Cover0 = 0.2f, Gloss = 0.22f, Missing = 0.05f };
                case 8: return new Style { Alt = C("#6A3148"), CurbAlt = C("#6A3148"), Metal = C("#C08A3C"), StoneA = C("#58527A"), StoneB = C("#454066"), Medal = C("#322D50"), Joint = C("#1A1634"), Curb = C("#625B86"), Cover = C("#322C52"), Wall = C("#322D4E"), Cover0 = 0.08f, Gloss = 0.5f, Uneven = 0.014f };
                default: return new Style { Alt = C("#8896B8"), Metal = C("#D09A4C"), StoneA = C("#66789F"), StoneB = C("#536489"), Medal = C("#43547A"), Joint = C("#1E2A47"), Curb = C("#7486AD"), Cover = C("#8FA3C8"), Wall = C("#46567C"), Cover0 = 0.08f, Gloss = 0.5f, JointGlow = 0.12f };
            }
        }

        internal sealed partial class Builder
        {
            private readonly TowerArenaSpec _spec;
            private readonly TowerArenaScene _s;
            private readonly Style _st;
            private readonly SceneryRng _rng;
            private readonly int _seed;
            private readonly List<ArenaGlow> _glows = new List<ArenaGlow>();
            private readonly List<Vector3> _occluders = new List<Vector3>();   // x, z, bán kính: bóng tiếp đất dưới chân vật
            private readonly List<Vector3> _taken = new List<Vector3>();       // x, z, bán kính: chỗ đã đặt vật

            public Builder(TowerArenaSpec spec)
            {
                _spec = spec;
                _s = new TowerArenaScene { Spec = spec, GateAngle = spec.GateAngle };
                for (int i = 0; i < TowerArenaScene.SectorCount; i++) _s.Sectors[i] = new MeshData("TowerSector" + i);
                _st = StyleOf(Theme);
                _seed = spec.Floor * 131 + Theme * 7;
                _rng = new SceneryRng(_seed);
            }

            private int Theme => Math.Max(0, Math.Min(Themes - 1, _spec.Theme));

            public TowerArenaScene Run()
            {
                if (_spec.IsCourt)
                {
                    CourtScene();
                    return _s;
                }
                Platform();
                Gate();
                switch (Theme)
                {
                    case 0: MushroomForest(); break;
                    case 1: MistLake(); break;
                    case 2: WindHill(); break;
                    case 3: CrystalCave(); break;
                    case 4: LavaLake(); break;
                    case 5: Swamp(); break;
                    case 6: SnowField(); break;
                    case 7: Desert(); break;
                    case 8: DarkCourt(); break;
                    default: StormTop(); break;
                }
                HazardProps();
                if (_spec.Boss) BossDressing();
                GroundMesh();
                Bake();
                return _s;
            }

            // ------------------------------------------------------------------ tiện ích đặt vật

            private void Glow(Vector3 at, float radius, float a, float b) => _glows.Add(new ArenaGlow(at, radius, a, b));

            private MeshData Sector(Vector3 at) => _s.Sectors[TowerArenaScene.SectorOf(at.X, at.Z)];

            /// <summary>1 thẻ cộng sáng: nửa rộng `w`, nửa cao `h` (m; `h` âm = lộn ngược, sáng từ trên xuống); hình 0 quầng, 2 cột sáng, 3 sao, 4 lửa, 5 sét, 6 hào quang.</summary>
            private void Shine(Vector3 at, float w, float h, int shape, Vector4 rgb, float power) => TowerSpire.LightCard(_s.Cards, at, w, h, shape, rgb, power, Rand((int)(at.X * 97f), (int)(at.Z * 31f), 821));

            /// <summary>Ngọn lửa động ở `at` (đáy lửa) cao cỡ `size` m + quầng ấm quanh lửa.</summary>
            private void Fire(Vector3 at, float size, Vector4 rgb, float power = 1.7f)
            {
                _s.Flames.Add(new Vector4(at, size));
                Shine(at + new Vector3(0f, size * 0.42f, 0f), size * 0.36f, size * 0.52f, 4, rgb, power);
                Shine(at + new Vector3(0f, size * 0.4f, 0f), size * 1.5f, size * 1.6f, 0, rgb, 0.5f);
            }

            /// <summary>Quầng đèn tròn mềm (đèn lồng, nấm, pha lê).</summary>
            private void Lamp(Vector3 at, float r, Vector4 rgb, float power = 0.6f) => Shine(at, r, r, 0, rgb, power);

            /// <summary>Cột sáng rọi từ trên xuống (nắng lọt tán cây, trần hang).</summary>
            private void Shaft(Vector3 foot, float w, float h, Vector4 rgb, float power) => Shine(foot + new Vector3(0f, h * 0.5f, 0f), w, -h * 0.5f, 2, rgb, power);

            /// <summary>Thác rộng `w` đổ từ `top` xuống `y1`, mặt quay về phía tâm sân; chảy ra trước `lip` m rồi rơi thẳng.</summary>
            private void Pour(Vector3 top, float y1, float w, float lip = 0.35f)
            {
                MeshData m = _s.Falls;
                float a = (float)Math.Atan2(top.Z, top.X), phase = Rand((int)(top.X * 13f), (int)(top.Z * 7f), 822);
                var into = new Vector3(-(float)Math.Cos(a), 0f, -(float)Math.Sin(a));
                var side = new Vector3(-into.Z, 0f, into.X);
                const int rows = 9;
                int start = m.VertexCount;
                float run = 0f;
                Vector3 last = default;
                for (int j = 0; j <= rows; j++)
                {
                    float t = j / (float)rows, d = lip * (float)Math.Sqrt(t);
                    Vector3 c = top + into * d + new Vector3(0f, (y1 - top.Y) * t * t, 0f);
                    if (j > 0) run += (c - last).Length();
                    last = c;
                    float ww = w * 0.5f * (1f + 0.35f * t), fade = Smooth(0f, 0.12f, t) * Smooth(1f, 0.82f, t);
                    for (int s = -1; s <= 1; s += 2) m.AddVertex(c + side * (s * ww), into, new Vector4(1f, 1f, 1f, fade), new Vector2(s, run * 1.3f), new Vector4(0f, 0f, 0f, phase));
                }
                for (int j = 0; j < rows; j++)
                {
                    int q = start + j * 2;
                    m.AddQuad(SceneryMat.Glow, q, q + 1, q + 3, q + 2);
                }
            }

            private void Occlude(Vector3 at, float r) => _occluders.Add(new Vector3(at.X, at.Z, r));

            /// <summary>Tìm chỗ trống theo cung (bán kính r0..r1): không đè vật khác, chừa lối cổng. false = hết chỗ.</summary>
            private bool Spot(float r0, float r1, float size, out Vector3 at, bool gateClear = true, int tries = 24)
            {
                for (int t = 0; t < tries; t++)
                {
                    float a = _rng.Range(0f, 2f * Pi), r = (float)Math.Sqrt(_rng.Range(r0 * r0, r1 * r1));
                    if (gateClear && r < GateDistance + 4.5f && Math.Abs(WrapAngle(a - _spec.GateAngle)) * r < 2.3f + size) continue;
                    var q = new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                    bool ok = true;
                    foreach (Vector3 k in _taken)
                    {
                        float d = k.Z + size;
                        if ((k.X - q.X) * (k.X - q.X) + (k.Y - q.Y) * (k.Y - q.Y) < d * d)
                        {
                            ok = false;
                            break;
                        }
                    }
                    if (!ok) continue;
                    _taken.Add(new Vector3(q.X, q.Y, size));
                    at = new Vector3(q.X, Height(q.X, q.Y), q.Y);
                    return true;
                }
                at = default;
                return false;
            }

            /// <summary>Chỗ cố định theo góc (rad, tính từ cổng) + bán kính.</summary>
            private Vector3 At(float fromGate, float r)
            {
                float a = _spec.GateAngle + fromGate;
                float x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                return new Vector3(x, Height(x, z), z);
            }

            private void Take(Vector3 at, float r)
            {
                _taken.Add(new Vector3(at.X, at.Z, r));
                Occlude(at, r);
            }

            /// <summary>Góc xoay (độ) để mặt vật quay vào tâm sân.</summary>
            private static float FaceIn(Vector3 at) => (float)(Math.Atan2(at.X, at.Z) * 180.0 / Math.PI);

            /// <summary>Khóm cỏ / dương xỉ dựng từng lá, màu gốc → ngọn tuỳ chủ đề tầng (dương xỉ: lá bản rộng, rủ hẳn ra ngoài).</summary>
            private void Tuft(Vector3 root, float h, float w, Vector4 low, Vector4 tip, bool fern)
            {
                float a0 = _rng.Range(0f, 2f * Pi);
                int blades = fern ? 9 : 10;
                for (int k = 0; k < blades; k++)
                {
                    float a = a0 + k * 2.39996f + _rng.Range(-0.3f, 0.3f), t = (k + 0.5f) / blades;
                    var d = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    Vector4 c = Pal.Mul(tip, _rng.Range(0.85f, 1.15f));
                    if (fern) FloraGen.Blade(_s.Plants, SceneryMat.Grass, root + d * (0.03f * w), d, h * _rng.Range(0.95f, 1.25f), h * 0.26f, _rng.Range(1.3f, 2.1f), low, c);
                    else FloraGen.Blade(_s.Plants, SceneryMat.Grass, root + d * (0.24f * w * (float)Math.Sqrt(t)), d, h * _rng.Range(0.65f, 1.1f), Math.Max(0.014f, h * 0.075f), _rng.Range(0.3f, 1.2f), low, c);
                }
            }

            /// <summary>Rải cỏ quanh viền: dày sát viền đá, thưa dần ra ngoài.</summary>
            private void Tufts(int count, float r0, float r1, float h, Vector4 low, Vector4 tip, float fernChance = 0f)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = _rng.Range(0f, 2f * Pi), t = _rng.Next(), r = Lerp(r0, r1, t * t);
                    if (r < GateDistance + 1.5f && Math.Abs(WrapAngle(a - _spec.GateAngle)) * r < 1.7f) continue;
                    float x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                    float s = _rng.Range(0.7f, 1.35f);
                    Vector4 v = Pal.Mul(tip, _rng.Range(0.8f, 1.2f));
                    Tuft(new Vector3(x, Height(x, z) - 0.02f, z), h * s, h * s * 1.5f, low, v, _rng.Chance(fernChance));
                }
            }

            // ------------------------------------------------------------------ mặt sân

            private float Cover(float x, float z)
            {
                float r = (float)Math.Sqrt(x * x + z * z);
                float n = Fbm(x * 0.55f + 11f, z * 0.55f - 4f, 3, 601 + _seed);
                float rim = Smooth(3f, 5.6f, r);
                float k = _st.Cover0 * (0.25f + 1.5f * rim);
                return Smooth(1f - k, 1.18f - k, n + 0.22f);
            }

            /// <summary>Màu 1 phiến đá: sắc riêng của phiến + vân loang + phủ rêu / tuyết / cát theo chủ đề.</summary>
            private PaintFn SlabPaint(Vector4 stone, int id, float cover = 1f)
            {
                float tone = 0.84f + 0.32f * Rand(id, _seed, 611), hue = Rand(id, _seed, 612) - 0.5f;
                Vector4 c0 = new Vector4(stone.X * tone * (1f + 0.07f * hue), stone.Y * tone, stone.Z * tone * (1f - 0.08f * hue), 0f);
                return (p, n) =>
                {
                    float v = Fbm(p.X * 1.7f, p.Z * 1.7f, 3, 613 + id % 7);
                    float stain = Smooth(0.56f, 0.78f, Fbm(p.X * 0.42f + 3f, p.Z * 0.42f, 2, 614 + _seed));
                    Vector4 c = Pal.Mul(c0, (0.86f + 0.28f * v) * (1f - 0.2f * stain));
                    float k = Cover(p.X, p.Z) * cover;
                    return Pal.WithA(Pal.Lerp(c, Pal.Mul(_st.Cover, 0.85f + 0.3f * v), k * 0.9f), 0f);
                };
            }

            private void Platform()
            {
                MeshData m = _s.Ground;
                var extra = new Vector4(_st.Gloss, 0f, 0f, 0.85f);
                // nền dưới khe: tối, chủ đề lửa / pha lê thì khe tự sáng
                int from = m.VertexCount;
                Shapes.Disc(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, -0.058f, 0f)), CurbIn + 0.25f, 48, (p, n) => _st.Joint);
                if (_st.JointGlow > 0f) SetOwn(m, from, _st.JointGlow, 0f);

                // giữa sân: 1 phiến tròn + 2 vòng phiến sẫm (nền của ấn)
                Vector4 medal = _st.Medal;
                PaintFn center = SlabPaint(medal, 1, 0.35f);
                Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(0.66f, -0.07f), new Vector2(0.66f, -0.012f), new Vector2(0.645f, 0f), new Vector2(0.62f, 0f), new Vector2(0.3f, 0f), new Vector2(0.001f, 0f) }, 24, center, extra);
                Row(m, 0.66f, 1.34f, 8, 0.022f, 0.13f, medal, extra, 10, 0.35f, 0.3f, 3, 1);
                Row(m, 1.34f, 2.02f, 12, 0.022f, 0.4f, Pal.Lerp(medal, _st.StoneB, 0.35f), extra, 30, 0.35f, 0.3f, 3, 1);
                // 3 vòng phiến lát
                Row(m, 2.02f, 3.0f, 14, 0.035f, 0.1f, _st.StoneA, extra, 50, 1f, 1f, 3, 2);
                Row(m, 3.0f, 4.1f, 20, 0.04f, 0.55f, _st.StoneB, extra, 80, 1f, 1f, 3, 2, 0f, _st.Alt);
                Row(m, 4.1f, CurbIn - 0.02f, 26, 0.045f, 0.2f, _st.StoneA, extra, 120, 1f, 1f, 3, 2, _st.Missing);
                if (_st.Metal.HasValue)   // vòng kim loại khảm: bắt nắng, viền quanh ấn và vòng giữa
                    foreach ((float r, float w) in new[] { (2.02f, 0.075f), (3f, 0.05f), (4.1f, 0.075f) })
                    {
                        int k0 = m.VertexCount;
                        Ring(m, r, w, 0.004f, 72, _st.Metal.Value, 0f, 0f);
                        for (int i = k0; i < m.VertexCount; i++)
                        {
                            m.Extra[i] = new Vector4(0.95f, 0.05f, 0f, 0f);
                            m.Uv[i] = default;   // nhận ánh sáng nướng như mặt sân
                        }
                    }
                Curb();
                Inlay();
            }

            private void Row(MeshData m, float r0, float r1, int count, float gap, float phase, Vector4 stone, Vector4 extra, int id, float cover, float uneven, int na, int nr, float missing = 0f, Vector4? alt = null)
            {
                for (int k = 0; k < count; k++)
                {
                    float a0 = (k + phase) / count * 2f * Pi, a1 = (k + 1 + phase) / count * 2f * Pi;
                    if (missing > 0f && Rand(id + k, _seed, 621) < missing)   // phiến vỡ mất: lộ đất, vài mảnh vụn
                    {
                        Vector2 c = Polar((r0 + r1) * 0.5f, (a0 + a1) * 0.5f);
                        for (int q = 0; q < 3; q++)
                            Boulder(m, new Vector3(c.X + _rng.Range(-0.32f, 0.32f), -0.075f, c.Y + _rng.Range(-0.32f, 0.32f)), new Vector3(_rng.Range(0.2f, 0.42f), 0.11f, _rng.Range(0.2f, 0.36f)), id + k * 3 + q, stone, _st.Cover, 0.6f, _rng.Range(0f, 360f), 1);
                        continue;
                    }
                    float u = _st.Uneven * uneven;
                    float y = -u * Rand(id + k, _seed, 622);
                    var tilt = new Vector2(Rand(id + k, _seed, 623) - 0.5f, Rand(id + k, _seed, 624) - 0.5f) * (u * 1.1f);
                    Slab(m, r0, r1, a0, a1, gap, y - 0.002f, tilt, 0.022f, 0.06f, na, nr, SlabPaint(alt.HasValue && k % 2 == 0 ? alt.Value : stone, id + k, cover), extra);
                }
            }

            private void Curb()
            {
                MeshData m = _s.Ground;
                if (Theme == 9) return;   // đỉnh tháp có lỗ châu mai riêng (StormTop)
                var extra = new Vector4(_st.Gloss * 0.6f, 0f, 0f, 1f);
                const int blocks = 30;
                for (int k = 0; k < blocks; k++)
                {
                    float a0 = k / (float)blocks * 2f * Pi, a1 = (k + 1) / (float)blocks * 2f * Pi, h = CurbTop + 0.035f * (Rand(k, _seed, 631) - 0.5f);
                    float sink = Rand(k, _seed, 632) < _st.Missing * 1.2f ? 0.1f : 0f;
                    var tilt = new Vector2(Rand(k, _seed, 633) - 0.5f, Rand(k, _seed, 634) - 0.5f) * (0.03f + sink * 0.5f);
                    Slab(m, CurbIn, CurbOut, a0, a1, 0.035f, h - sink, tilt, 0.045f, 0.42f, 3, 2, SlabPaint(_st.CurbAlt.HasValue && k % 3 == 0 ? _st.CurbAlt.Value : _st.Curb, 200 + k), extra);
                }
            }

            /// <summary>Ấn phát sáng: biểu tượng chủ đề giữa sân, vòng chữ cổ, 8 mạch sáng toả ra tới vòng báo mép bãi. Sáng chạy dọc nét (ArenaFlow kiểu 4).</summary>
            private void Inlay()
            {
                MeshData m = _s.Runes;
                float g = _st.Inlay;
                const float y = 0.012f;
                foreach ((Vector2[] pts, bool closed, float w) in Emblem(Theme))
                {
                    var p = new List<Vector2>();
                    float rot = _spec.GateAngle - Pi * 0.5f, c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
                    foreach (Vector2 q in pts) p.Add(new Vector2(q.X * c - q.Y * s, q.X * s + q.Y * c) * 1.02f);   // đỉnh biểu tượng hướng về cổng
                    LightStrip(m, p, w, y, closed, 0.62f * g, 0f, 1f);
                }
                LightRing(m, 1.29f, 0.03f, y, 48, 0.45f * g, 0f, 0.7f);
                LightRing(m, 1.99f, 0.05f, y, 56, 0.55f * g, 0f, -0.8f);
                const int runes = 18;
                for (int k = 0; k < runes; k++) LightRune(m, 1.64f, k / (float)runes * 2f * Pi, 0.36f, 0.032f, y, 700 + k + Theme * 40, 0.5f * g, 0f);
                // mạch sáng: 8 đường, giữa đường có nút thoi
                for (int k = 0; k < 8; k++)
                {
                    float a = _spec.GateAngle + (k + 0.5f) / 8f * 2f * Pi;
                    LightStrip(m, new[] { Polar(2.06f, a), Polar(3.32f, a) }, 0.03f, y, false, 0.3f * g, 0f, 1.4f, k * 0.8f);
                    LightStrip(m, new[] { Polar(3.78f, a), Polar(5.2f, a) }, 0.03f, y, false, 0.3f * g, 0f, 1.4f, 1.72f + k * 0.8f);
                    Vector2 q = Polar(3.55f, a), rd = Polar(1f, a), tg = new Vector2(-rd.Y, rd.X);
                    LightStrip(m, new[] { q + rd * 0.17f, q + tg * 0.12f, q - rd * 0.17f, q - tg * 0.12f }, 0.032f, y, true, 0.5f * g, 0f, 0.8f, k);
                }
                // vòng báo mép bãi: 2 nét, nét trong đứt quãng
                float edge = _spec.Radius + 0.08f;
                LightRing(m, edge, 0.05f, y, 72, 0.5f * g, 0f, 0.5f);
                for (int k = 0; k < 24; k++)
                {
                    float a = k / 24f * 2f * Pi;
                    LightRing(m, edge - 0.15f, 0.024f, y, 3, 0.3f * g, 0f, 0.5f, a + 0.03f, a + 0.2f);
                }
                Glow(new Vector3(0f, 0.25f, 0f), 2.9f, 0.32f * g, 0f);
            }

            // ------------------------------------------------------------------ cổng lên tầng

            private void Gate()
            {
                float a = _spec.GateAngle, yaw = YawOut(a);
                Vector2 q = Polar(GateDistance, a);
                var at = new Vector3(q.X, 0f, q.Y);
                _s.GatePos = at;
                MeshData m = _s.Gate;
                Matrix4x4 xf = Shapes.Place(at, yaw);
                float k = _spec.Boss ? 1.12f : 1f;
                float w = 1.9f * k, h = 2.75f * k, pw = 0.62f * k;
                Vector4 stone = _st.Curb;
                PaintFn P(int id) => (p, n) =>
                {
                    float v = Noise3.Fbm(p * 1.7f + new Vector3(id * 1.3f, 0.4f, _seed), 2), tone = 0.84f + 0.3f * Rand(id, 7, 641);
                    Vector4 c = Pal.Mul(stone, (0.7f + 0.5f * v) * tone);
                    return Pal.WithA(Pal.Lerp(c, _st.Cover, Math.Min(1f, _st.Cover0 * 1.4f) * Smooth(0.5f, 0.9f, n.Y)), 0f);
                };
                var ex = new Vector4(_st.Gloss * 0.5f, 0f, 0f, 1f);
                Matrix4x4 L(float x, float y, float z, float tz = 0f) => Shapes.Place(new Vector3(x, y, z), 0f, 1f, 0f, tz) * xf;
                // bệ + 2 bậc bước lên
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, -0.62f, 0.35f), new Vector3(w + pw * 2f + 1.1f, 1.5f, 2.3f), P(1), 0.05f, ex);
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, 0.0f, -0.72f), new Vector3(w + 0.5f, 0.22f, 0.5f), P(2), 0.03f, ex);
                // 2 trụ: 4 khối xếp, đế + mũ
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * (w + pw) * 0.5f;
                    Shapes.RoundedBox(m, SceneryMat.Solid, L(x, 0.24f, 0f), new Vector3(pw * 1.35f, 0.26f, pw * 1.45f), P(3 + s), 0.04f, ex);
                    const int n = 4;
                    float ph = h - 0.36f;
                    for (int i = 0; i < n; i++)
                        Shapes.RoundedBox(m, SceneryMat.Solid, L(x, 0.37f + ph * (i + 0.5f) / n, 0f), new Vector3(pw * (0.98f + 0.05f * Rand(i, s + 3, 642)), ph / n * 0.975f, pw * 1.12f), P(10 + i * 2 + s), 0.035f, ex);
                    Shapes.RoundedBox(m, SceneryMat.Solid, L(x, 0.4f + h - 0.3f, 0f), new Vector3(pw * 1.3f, 0.2f, pw * 1.4f), P(20 + s), 0.04f, ex);
                    // mạch sáng dọc mặt trụ
                    int f0 = m.VertexCount;
                    for (int i = 0; i < 3; i++)
                        Shapes.RoundedBox(m, SceneryMat.Solid, L(x, 0.78f + i * 0.62f * k, -pw * 0.565f), new Vector3(0.055f, 0.4f * k, 0.03f), Shapes.Flat(new Vector4(0.92f, 0.94f, 0.96f, 0f)), 0f, default);
                    SetOwn(m, f0, 1.0f, 0f);
                }
                // vòm: các viên đá nêm
                const int vous = 9;
                float ro = w * 0.5f + pw * 0.62f, ri = w * 0.5f, sy = 0.37f + h - 0.2f - ro * 0.42f;
                for (int i = 0; i < vous; i++)
                {
                    float t0 = i / (float)vous, ang = Pi * (1f - (t0 + 0.5f / vous)), rm = (ro + ri) * 0.5f;
                    bool key = i == vous / 2;
                    var size = new Vector3(Pi * rm / vous * 1.05f, (ro - ri) * (key ? 1.35f : 1f), pw * (key ? 1.3f : 1.12f));
                    Shapes.RoundedBox(m, SceneryMat.Solid, L((float)Math.Cos(ang) * rm, sy + (float)Math.Sin(ang) * rm * 0.82f + (key ? 0.06f : 0f), 0f, ang * 180f / Pi - 90f), size, P(30 + i), 0.035f, ex);
                }
                float topY = sy + ro * 0.82f;
                // viên khoá vòm: ngọc sáng
                int g0 = m.VertexCount;
                Shapes.Ico(m, SceneryMat.Solid, L(0f, topY - 0.1f, -pw * 0.72f), new Vector3(0.13f, 0.17f, 0.09f) * k, 1, null, Shapes.Flat(new Vector4(0.95f, 0.95f, 0.95f, 0f)), smooth: false);
                SetOwn(m, g0, 1.5f, 0f);
                // màng năng lượng: hình cửa vòm, mép mờ dần (A đỉnh)
                MeshData d = _s.GateDoor;
                const int cols = 14, rows = 12;
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= cols; i++)
                {
                    float u = i / (float)cols, v = j / (float)rows, x = (u - 0.5f) * (w + 0.12f);
                    float roof = sy + (float)Math.Sqrt(Math.Max(0f, 1f - x * x / (ri * ri * 1.08f))) * ri * 0.82f + 0.05f;
                    Vector3 p = Vector3.Transform(new Vector3(x, Lerp(0.12f, roof, v), 0.02f), xf);
                    d.AddVertex(p, Vector3.UnitY, new Vector4(0f, 0f, 0f, 1f), new Vector2(u, v));
                }
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int e = j * (cols + 1) + i;
                    d.AddQuad(SceneryMat.Glow, e, e + cols + 1, e + cols + 2, e + 1);
                }
                Vector2 fr = Polar(GateDistance - 1f, a);
                Glow(new Vector3(fr.X, 1.2f, fr.Y), 3.6f, 0.75f, 0f);
                Lamp(at + new Vector3(0f, 1.6f, 0f), 2.6f * k, C(TowerArenaLook.Of(Theme).GlowA), 0.4f);
                _taken.Add(new Vector3(q.X, q.Y, 2.2f));
                Occlude(at, 1.9f);
            }

            // ------------------------------------------------------------------ đồ của luật bãi

            private void HazardProps()
            {
                MeshData m = _s.Low;
                foreach (Vector3 p in _spec.Pillars)   // Hang Pha Lê: cụm tinh thể chặn đường, đứng trong bãi nên cao vừa phải
                {
                    var at = new Vector3(p.X, 0f, p.Y);
                    bool cyan = (p.X + p.Y) > 0f;
                    Vector4 dark = cyan ? C("#1E5B86") : C("#4A2A8C"), bright = cyan ? C("#8FF0FF") : C("#D9B0FF");
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k / 6f * 2f * Pi + 0.3f;
                        Boulder(m, at + new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * p.Z * 0.95f + new Vector3(0f, -0.04f, 0f), new Vector3(0.3f, 0.2f, 0.26f), 40 + k, _st.StoneB, _st.Cover, 0.1f, k * 57f);
                    }
                    Crystal(m, at + new Vector3(0f, -0.1f, 0f), new Vector3(0.05f, 1f, -0.04f), 1.85f, p.Z * 0.62f, 0.3f, dark, bright, 1.05f);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k / 5f * 2f * Pi + p.X;
                        var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                        Crystal(m, at + o * p.Z * 0.5f - new Vector3(0f, 0.08f, 0f), o * 0.42f + Vector3.UnitY, 0.75f + 0.35f * Rand(k, (int)(p.X * 10f), 651), p.Z * 0.3f, a, dark, bright, 1f);
                    }
                    Glow(at + new Vector3(0f, 0.55f, 0f), 2.2f, cyan ? 0f : 0.9f, cyan ? 0.9f : 0f);
                    Occlude(at, p.Z * 1.2f);
                }
                foreach (Vector3 p in _spec.Pools) Pool(p);
                foreach (Vector3 p in _spec.Lamps)   // Thành Cổ: 4 cột đèn, vòng sáng ấm trên nền là chỗ nhìn rõ
                {
                    var at = new Vector3(p.X, 0f, p.Y);
                    Vector4 iron = C("#2B2740");
                    var ex = new Vector4(0.5f, 0f, 0f, 0.3f);
                    Prism(m, Shapes.Place(at), 8, 0.2f, 0.16f, 0.07f, 0f, Shapes.Flat(_st.Curb), Shapes.Flat(_st.Curb), new Vector4(0.1f, 0f, 0f, 1f));
                    Shapes.Tube(m, SceneryMat.Solid, new[] { at + new Vector3(0f, 0.05f, 0f), at + new Vector3(0f, 1.02f, 0f) }, new[] { 0.045f, 0.03f }, 7, Shapes.Flat(iron), extra: ex);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k / 4f * 2f * Pi + Pi / 4f;
                        var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * 0.1f;
                        Shapes.Tube(m, SceneryMat.Solid, new[] { at + new Vector3(0f, 1f, 0f), at + o + new Vector3(0f, 1.06f, 0f), at + o + new Vector3(0f, 1.3f, 0f), at + o * 0.3f + new Vector3(0f, 1.4f, 0f) }, new[] { 0.014f, 0.014f, 0.014f, 0.01f }, 4, Shapes.Flat(iron), extra: ex);
                    }
                    int from = m.VertexCount;
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at + new Vector3(0f, 1.18f, 0f)), new Vector3(0.085f, 0.11f, 0.085f), 1, null, Shapes.Flat(new Vector4(1f, 0.95f, 0.85f, 0f)));
                    SetOwn(m, from, 0f, 1.9f);
                    Prism(m, Shapes.Place(at + new Vector3(0f, 1.33f, 0f)), 6, 0.16f, 0.02f, 0.12f, 0f, Shapes.Flat(iron), Shapes.Flat(iron), ex);
                    Glow(at + new Vector3(0f, 1.1f, 0f), 2.1f, 0f, 1.25f);
                    Glow(at + new Vector3(0f, 0.3f, 0f), Math.Max(1.2f, p.Z), 0f, 0.5f);
                    Fire(at + new Vector3(0f, 1.1f, 0f), 0.26f, C("#FFB65A"), 1.5f);
                    Lamp(at + new Vector3(0f, 1.18f, 0f), 0.85f, C("#FFB65A"), 0.55f);
                }
            }

            /// <summary>Vũng lầy trên sân: mặt nước đục, bờ rêu lởm chởm, vài lá bèo (vẽ bằng shader nước).</summary>
            private void Pool(Vector3 p)
            {
                MeshData w = _s.Water;
                const int seg = 28;
                float Edge(float a) => p.Z * (0.93f + 0.12f * Fbm((float)Math.Cos(a) * 1.7f + p.X, (float)Math.Sin(a) * 1.7f + p.Y, 2, 661));
                int c = w.AddVertex(new Vector3(p.X, 0.016f, p.Y), Vector3.UnitY, new Vector4(0.95f, 0f, 0f, 1f), new Vector2(p.X, p.Y)), first = w.VertexCount;
                for (int j = 0; j < 2; j++)
                for (int k = 0; k <= seg; k++)
                {
                    float a = k / (float)seg * 2f * Pi, r = Edge(a) * (j == 0 ? 0.72f : 1f);
                    var q = new Vector3(p.X + (float)Math.Cos(a) * r, 0.016f, p.Y + (float)Math.Sin(a) * r);
                    w.AddVertex(q, Vector3.UnitY, new Vector4(j == 0 ? 0.9f : 0.55f, j == 0 ? 0f : 0.7f, 0f, 1f), new Vector2(q.X, q.Z));
                }
                for (int k = 0; k < seg; k++)
                {
                    w.AddTri(SceneryMat.Water, c, first + k + 1, first + k);
                    w.AddQuad(SceneryMat.Water, first + k, first + k + 1, first + seg + 2 + k, first + seg + 1 + k);
                }
                MeshData m = _s.Low;
                int stones = (int)(p.Z * 13f);
                for (int k = 0; k < stones; k++)
                {
                    float a = (k + _rng.Range(-0.3f, 0.3f)) / stones * 2f * Pi, r = Edge(a) + 0.04f;
                    Boulder(m, new Vector3(p.X + (float)Math.Cos(a) * r, -0.02f, p.Y + (float)Math.Sin(a) * r), new Vector3(_rng.Range(0.16f, 0.3f), _rng.Range(0.07f, 0.13f), _rng.Range(0.14f, 0.22f)), 670 + k, _st.StoneB, _st.Cover, 0.85f, a * 57f, 0);
                }
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 1.9f + p.X * 3f, r = p.Z * (0.35f + 0.3f * Rand(k, (int)(p.Y * 10f), 672));
                    m.Append(FloraGen.LilyPad(k + (int)(p.X * 10f), 0.11f + 0.05f * Rand(k, 3, 673), k == 1), Matrix4x4.CreateTranslation(p.X + (float)Math.Cos(a) * r, 0.022f, p.Y + (float)Math.Sin(a) * r), new Vector4(0.5f, 0.55f, 0.3f, 1f));
                }
                Glow(new Vector3(p.X, 0.1f, p.Y), p.Z * 1.5f, 0.35f, 0f);
            }

            // ------------------------------------------------------------------ đất quanh sân

            /// <summary>Đất quanh sân theo chủ đề (độ cao, m). Trong viền = 0.</summary>
            private float Height(float x, float z)
            {
                if (_spec.IsCourt) return CourtHeight(x, z);
                float r = (float)Math.Sqrt(x * x + z * z);
                float o = Smooth(CurbOut, CurbOut + 2.4f, r), flat = Smooth(CurbOut + 0.8f, CurbOut + 5f, r);   // flat: đất phẳng lâu hơn cạnh viền, khỏi nhô lên cắt mất vầng sáng nằm trên đất
                float n = Fbm(x * 0.21f + _seed, z * 0.21f, 3, 681), fine = Fbm(x * 0.7f, z * 0.7f + _seed, 2, 682);
                switch (Theme)
                {
                    case 0: return -0.05f + flat * ((n - 0.42f) * 0.9f + (fine - 0.5f) * 0.16f) + Smooth(10f, 26f, r) * 1.6f * n;
                    case 1: return LakeBed(x, z, r, n);
                    case 2: return -0.04f + o * (n - 0.45f) * 0.5f - Smooth(9.5f, 24f, r) * 10f + Smooth(30f, 60f, r) * 7f * Fbm(x * 0.05f, z * 0.05f, 2, 683);
                    case 3: return -0.08f + flat * (n - 0.45f) * 0.9f - CliffK(x, z, r, 8.6f, 2.6f) * 8f + Smooth(24f, 40f, r) * 13f * (0.6f + 0.6f * n);
                    case 4: return LavaBed(x, z, r, n);
                    case 5: return -0.5f + Smooth(0.36f, 0.66f, Fbm(x * 0.19f + _seed * 0.37f, z * 0.19f, 3, 684)) * 0.72f + (fine - 0.5f) * 0.1f - 0.1f * (1f - o);
                    case 6: return -0.03f + o * (0.16f + (n - 0.45f) * 1.1f) + (fine - 0.5f) * 0.05f * o + Smooth(11f, 30f, r) * 2.4f * n;
                    case 7:
                    {
                        float h = -0.06f + o * Dunes(x, z) * Smooth(6f, 14f, r);
                        foreach (Vector3 i in _islets)   // ốc đảo: lòng chảo nước
                        {
                            float d = (float)Math.Sqrt((x - i.X) * (x - i.X) + (z - i.Y) * (z - i.Y)) / i.Z;
                            h = Lerp(h, -0.55f, Smooth(1.25f, 0.6f, d + (n - 0.5f) * 0.3f));
                        }
                        return h;
                    }
                    case 8: return -0.12f - CliffK(x, z, r, 9.6f, 0.7f) * 12f;
                    default: return -0.12f - Smooth(7.62f, 7.7f, r) * 14f;
                }
            }

            /// <summary>0 trên mặt bằng → 1 dưới vực: mép vực lởm chởm quanh bán kính `edge`, chừa bệ cổng.</summary>
            private float CliffK(float x, float z, float r, float edge, float soft)
            {
                float a = (float)Math.Atan2(z, x);
                float e = edge + 2.6f * (Fbm((float)Math.Cos(a) * 2.3f + 5f, (float)Math.Sin(a) * 2.3f + _seed, 3, 685) - 0.5f);
                float g = Math.Abs(WrapAngle(a - _spec.GateAngle)) * r;
                e = Math.Max(e, Lerp(GateDistance + 2.4f, 0f, Smooth(1.8f, 3.4f, g)));
                return Smooth(e, e + soft, r);
            }

            private static float Dunes(float x, float z)
            {
                float w = Fbm(x * 0.07f, z * 0.07f, 2, 686) * 5f, s = (float)Math.Sin((x * 0.35f + z * 0.62f + w) * 0.75f) * 0.5f + 0.5f;
                return (float)Math.Pow(s, 1.7) * 1.7f + 0.8f * Fbm(x * 0.09f + 4f, z * 0.09f, 2, 687) - 0.25f;
            }

            private readonly List<Vector3> _islets = new List<Vector3>();   // x, z, bán kính: cồn / mỏm đá nổi trên hồ

            private float LakeBed(float x, float z, float r, float n)
            {
                float h = -1.15f + (n - 0.5f) * 0.5f + 0.75f * Smooth(CurbOut + 1.1f, CurbOut - 0.1f, r);
                foreach (Vector3 i in _islets)
                {
                    float d = (float)Math.Sqrt((x - i.X) * (x - i.X) + (z - i.Y) * (z - i.Y)) / i.Z;
                    h = Math.Max(h, 0.12f - 1.35f * Smooth(0.5f, 1.35f, d) + (n - 0.5f) * 0.25f);
                }
                return Math.Max(h, Lerp(-1.2f, 1.6f, Smooth(27f, 44f, r)) * (0.4f + n));
            }

            private float LavaBed(float x, float z, float r, float n)
            {
                float h = -1.4f;
                foreach (Vector3 i in _islets)
                {
                    float d = (float)Math.Sqrt((x - i.X) * (x - i.X) + (z - i.Y) * (z - i.Y)) / i.Z;
                    h = Math.Max(h, -0.28f - 1.3f * Smooth(0.6f, 1.15f, d + (n - 0.5f) * 0.6f) + (n - 0.5f) * 0.5f);
                }
                return Math.Max(h, Lerp(-1.4f, 5f, Smooth(26f, 44f, r)) * (0.3f + n));
            }

            private void GroundLook(float x, float z, float y, float slope, out Vector4 col, out Vector4 extra)
            {
                float r = (float)Math.Sqrt(x * x + z * z);
                float n = Fbm(x * 0.33f, z * 0.33f, 3, 691 + Theme), big = Fbm(x * 0.09f + 7f, z * 0.09f, 2, 692 + Theme), fine = Fbm(x * 1.6f, z * 1.6f, 2, 693);
                float steep = Smooth(0.55f, 1.3f, slope);
                extra = new Vector4(0.05f, 0f, 0f, 0.4f);
                switch (Theme)
                {
                    case 0:
                        col = Pal.Lerp(C("#2F5A44"), C("#3D3A66"), Smooth(0.42f, 0.66f, big));
                        col = Pal.Lerp(col, C("#4C7F4E"), Smooth(0.55f, 0.75f, n) * 0.7f);
                        break;
                    case 1:
                        col = Pal.Lerp(C("#3A5A55"), C("#5C7A5C"), Smooth(-0.3f, 0.05f, y));
                        col = Pal.Lerp(col, C("#1E3A40"), Smooth(-0.4f, -1f, y));
                        extra.X = 0.3f;
                        break;
                    case 2:
                        col = Pal.Lerp(C("#5E8F38"), C("#89AC4C"), Smooth(0.4f, 0.68f, big));
                        col = Pal.Lerp(col, C("#A4B25C"), Smooth(0.6f, 0.78f, n) * 0.55f);
                        col = Pal.Lerp(col, C("#8E8A70"), steep * 0.75f);
                        break;
                    case 3:
                        col = Pal.Lerp(C("#3D2F6B"), C("#57439A"), Smooth(0.4f, 0.7f, n));
                        col = Pal.Lerp(col, C("#231743"), steep * 0.7f);
                        extra.X = 0.35f;
                        break;
                    case 4:
                        col = Pal.Lerp(C("#2E2222"), C("#4A3834"), Smooth(0.4f, 0.7f, n));
                        extra.W = 1f;
                        break;
                    case 5:
                    {
                        float wet = Smooth(0.02f, -0.22f, y);
                        col = Pal.Lerp(C("#4A5A2A"), C("#5F7A30"), Smooth(0.4f, 0.65f, n));
                        col = Pal.Lerp(col, C("#3A3A22"), Smooth(0.5f, 0.7f, big) * 0.7f);
                        col = Pal.Lerp(col, C("#23281A"), wet);
                        extra.X = 0.12f + 0.45f * wet;
                        break;
                    }
                    case 6:
                        col = Pal.Lerp(C("#E9F2FA"), C("#C4DAEE"), Smooth(0.35f, 0.7f, n));
                        col = Pal.Lerp(col, C("#8FA9C4"), steep * 0.6f);
                        extra.X = 0.25f;
                        extra.W = 0.15f;
                        break;
                    case 7:
                    {
                        float ripple = 0.5f + 0.5f * (float)Math.Sin((x * 0.8f + z * 1.3f + big * 9f) * 3.1f);
                        col = Pal.Lerp(C("#DDB47A"), C("#EBCB95"), ripple * 0.5f + 0.5f * n);
                        col = Pal.Lerp(col, C("#C4935C"), steep * 0.45f);
                        extra.W = 0.1f;
                        break;
                    }
                    case 8:
                        col = Pal.Lerp(C("#353052"), C("#45406A"), n);
                        col = Pal.Lerp(col, C("#1D1936"), steep);
                        extra = new Vector4(0.3f, 0f, 0f, 1f);
                        break;
                    default:
                        col = Pal.Mul(_st.Wall, 0.8f + 0.4f * n);
                        extra = new Vector4(0.3f, 0f, 0f, 1f);
                        break;
                }
                col = Pal.Mul(col, 0.86f + 0.28f * fine);
                float ao = 1f;
                ao -= 0.5f * Smooth(CurbOut + 0.7f, CurbOut, r);   // chân viền đá
                foreach (Vector3 q in _occluders)
                {
                    float d2 = (q.X - x) * (q.X - x) + (q.Y - z) * (q.Y - z), rr = q.Z * 1.7f;
                    if (d2 < rr * rr) ao *= 1f - 0.5f * Smooth(1f, 0.25f, (float)Math.Sqrt(d2) / rr);
                }
                col = Pal.WithA(Pal.Mul(col, Math.Max(0.25f, ao)), 0f);
            }

            private void GroundMesh()
            {
                MeshData m = _s.Ground;
                var rings = new List<float>();
                float far = Theme == 9 ? 7.75f : Theme == 8 ? 13.5f : 62f;
                for (float r = CurbOut - 0.12f; r < far;)
                {
                    rings.Add(r);
                    r += r < 10f ? 0.42f : r < 16f ? 0.7f : r < 28f ? 1.5f : 5f;
                }
                rings.Add(far);
                if (Theme == 9)   // mặt tháp sát lỗ châu mai rồi dựng đứng xuống mây
                {
                    rings.Clear();
                    rings.AddRange(new[] { CurbIn - 0.05f, 6.2f, 7.0f, 7.6f, 7.64f, 7.7f });
                }
                const int seg = 112;
                int prev = -1, start = m.VertexCount;
                var tmp = new MeshData();
                foreach (float r in rings)
                {
                    int first = tmp.VertexCount;
                    for (int k = 0; k < seg; k++)
                    {
                        float a = k * 2f * Pi / seg, x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                        float y = Height(x, z);
                        const float e = 0.35f;
                        float gx = (Height(x + e, z) - Height(x - e, z)) / (2f * e), gz = (Height(x, z + e) - Height(x, z - e)) / (2f * e);
                        GroundLook(x, z, y, (float)Math.Sqrt(gx * gx + gz * gz), out Vector4 c, out Vector4 ex);
                        tmp.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, default, ex);
                    }
                    if (prev >= 0)
                        for (int k = 0; k < seg; k++)
                        {
                            int k1 = (k + 1) % seg;
                            tmp.AddQuad(SceneryMat.Solid, prev + k, prev + k1, first + k1, first + k);
                        }
                    prev = first;
                }
                tmp.RecalculateNormals(false);
                m.Append(tmp);
            }

            // ------------------------------------------------------------------ nướng ánh sáng

            /// <summary>Hắt sáng từ các chỗ phát sáng lên từng đỉnh: UV0 = (nguồn A, nguồn B). Đỉnh tự đặt (Own) thì giữ.</summary>
            private void Bake()
            {
                foreach (MeshData m in _s.All())
                {
                    if (m.IsEmpty || m == _s.GateDoor || m == _s.Water || m == _s.Flow || m == _s.Plants || m == _s.Drum || m == _s.Spin || m == _s.Runes || m == _s.Cards || m == _s.Falls) continue;
                    var solid = new bool[m.VertexCount];
                    foreach (int i in m.Tris[(int)SceneryMat.Solid]) solid[i] = true;
                    for (int i = 0; i < m.VertexCount; i++)
                    {
                        if (!solid[i]) continue;   // lá / cỏ: UV0 là ô ảnh
                        Vector2 uv = m.Uv[i];
                        if (uv.X <= -1f)
                        {
                            m.Uv[i] = new Vector2(-1f - uv.X, -1f - uv.Y);
                            continue;
                        }
                        float a = 0f, b = 0f;
                        Vector3 p = m.Pos[i], n = m.Nrm[i];
                        foreach (ArenaGlow g in _glows)
                        {
                            Vector3 d = g.Pos - p;
                            float d2 = d.LengthSquared(), r2 = g.Radius * g.Radius;
                            if (d2 >= r2) continue;
                            float k = 1f - d2 / r2, len = (float)Math.Sqrt(d2);
                            k *= k * (0.28f + 0.72f * Math.Max(0f, len > 1e-3f ? Vector3.Dot(n, d / len) : 1f));
                            a += g.A * k;
                            b += g.B * k;
                        }
                        m.Uv[i] = new Vector2(Math.Min(a, 2.5f), Math.Min(b, 2.5f));
                    }
                }
            }
        }
    }
}
