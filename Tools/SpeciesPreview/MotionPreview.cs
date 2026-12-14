using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Newtonsoft.Json;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tools
{
    /// <summary>
    /// Xem trước chuyển động thân da liền (Phase 20.4): chạy <see cref="CreatureMotion"/> theo kịch bản (đi, chạy, rình, vồ, cào, gầm, bay, trườn,
    /// cuộn, ngủ, thủ...), bọc da bằng C# thuần đúng như SkinnedMeshRenderer, xuất PLY + JSON (mắt theo tư thế) cho Blender dựng ảnh.
    ///
    ///     dotnet run --project Tools/SpeciesPreview -c Release -- --motion &lt;thư mục&gt; [all|cat|tiger|sparrow|snake|dragon]
    ///     blender -b -P Tools/Blender/sculpt_render.py -- &lt;thư mục&gt; all &lt;thư mục ảnh&gt; 360 24
    ///     python3 Tools/Blender/sculpt_sheet.py &lt;thư mục&gt; &lt;thư mục ảnh&gt; &lt;bảng.jpg&gt; "&lt;tiêu đề&gt;" 5
    /// </summary>
    public static class MotionPreview
    {
        private sealed class Shot
        {
            public string File, Name;
            public Action<CreatureMotion> Setup;
            public float Seconds;
        }

        private static readonly (Species sp, AdultForm form)[] Cast =
        {
            (Species.Cat, AdultForm.Fire), (Species.Tiger, AdultForm.Light), (Species.Sparrow, AdultForm.Water), (Species.Snake, AdultForm.Shadow), (Species.Dragon, AdultForm.Fire),
        };

        public static void Run(string outDir, string which)
        {
            Directory.CreateDirectory(outDir);
            var index = new List<object>();
            foreach (var (sp, form) in Cast)
            {
                string key = sp.ToString().ToLowerInvariant();
                bool needs = which == "needs";   // Phase 24: cử chỉ báo nhu cầu + vờn bóng của mèo
                bool held = which == "held";     // 13/12: dáng giữ lâu trong vườn (ngồi ghế, đuổi đuôi, nằm ngửa, nhồi đệm, cào cây)
                if ((needs || held) && sp != Species.Cat) continue;
                if (!needs && !held && which != "all" && which != key) continue;
                PetDna d = DnaGenerator.Random(new SeededRandom(700 + (ulong)sp), 1, sp, 0);
                SculptSpec spec = SpeciesSculpt.For(d, EvolutionStage.Adult, form);
                SculptMesh mesh = Sculptor.Build(spec);
                SpeciesDef def = SpeciesCatalog.Get(sp);
                var pos = new Vector3[mesh.VertexCount];
                var nrm = new Vector3[mesh.VertexCount];
                int n = 0;
                foreach (Shot s in held ? HeldShots() : needs ? NeedShots() : ShotsFor(sp))
                {
                    CreatureMotion cm = CreatureMotion.Create(spec, def, 7);
                    cm.Scale = spec.Scale;
                    s.Setup(cm);
                    int steps = Math.Max(1, (int)Math.Round(s.Seconds * 60f));
                    for (int i = 0; i < steps; i++) cm.Update(1f / 60f);
                    Matrix4x4 root = MotionSkin.RootMatrix(cm);
                    MotionSkin.Apply(mesh, cm.Rig, root, pos, nrm);
                    string file = $"{key}_{n++:00}";
                    WritePly(Path.Combine(outDir, file + ".ply"), mesh, pos, nrm);
                    var eyes = new List<object>();
                    foreach (SculptEye e in spec.Eyes)
                    {
                        Matrix4x4 bm = e.Bone >= 0 ? MotionSkin.BoneMatrix(cm.Rig, e.Bone, root) : root;
                        Vector3 c = Vector3.Transform(e.Center, bm);
                        Vector3 f = Vector3.Normalize(Vector3.TransformNormal(e.Forward, bm));
                        Vector3 u = Vector3.Normalize(Vector3.TransformNormal(e.Up, bm));
                        eyes.Add(new
                        {
                            center = V(c), forward = V(f), up = V(u), radius = e.Radius, iris = new[] { e.Iris.R, e.Iris.G, e.Iris.B }, pupil = new[] { e.PupilX, e.PupilY },
                            side = e.Side, glow = Math.Max(e.Glow, cm.EyeGlow), open = cm.EyeOpen,
                        });
                    }
                    File.WriteAllText(Path.Combine(outDir, file + ".json"), JsonConvert.SerializeObject(new { file, name = s.Name, scale = spec.Scale, eyes }, Formatting.Indented));
                    index.Add(new { file, name = s.Name });
                    Console.WriteLine($"{file}: {s.Name} · gốc {cm.RootPos.Y:0.###} · mắt {cm.EyeOpen:0.##}");
                }
            }
            File.WriteAllText(Path.Combine(outDir, "index.json"), JsonConvert.SerializeObject(index, Formatting.Indented));
        }

        // ---------------------------------------------------------------- kịch bản từng loài

        private static Shot S(string name, float seconds, Action<CreatureMotion> setup) => new Shot { Name = name, Seconds = seconds, Setup = setup };

        private static Shot Idle(string name, IdleAct act, float at) => S(name, at, c => c.PlayIdle(act, 2.6f));

        private static Shot Atk(string name, AttackMotion m, float windup, float at, float hold = 0f) => S(name, at, c => c.PlayAttack(m, windup, hold));

        private static IEnumerable<Shot> HeldShots() => new List<Shot>
        {
            S("Ngồi ghế (ngồi gọn)", 1.5f, c => c.SitGoal = 1f),
            S("Đuổi đuôi: cong người chạy vòng", 1.5f, c => { c.BendGoal = 60f; c.Speed = 1.3f; }),
            S("Đuổi đuôi: khựng lại", 1.5f, c => c.BendGoal = 70f),
            S("Nằm ngửa phơi bụng", 3f, c => c.BellyGoal = 1f),
            S("Nằm ngửa (model Hunyuan cứng)", 3f, c => { c.RigidMesh = true; c.BellyGoal = 1f; }),
            S("Nhồi đệm (chân trái)", 1.1f, c => c.KneadGoal = 1f),
            S("Nhồi đệm (chân phải)", 1.55f, c => c.KneadGoal = 1f),
            Idle("Cào cây: bám cao", IdleAct.ClawTree, 1.2f),
            Idle("Cào cây: kéo xuống", IdleAct.ClawTree, 1.5f),
        };

        private static IEnumerable<Shot> ShotsFor(Species sp)
        {
            var common = new List<Shot> { S("Đứng", 1f, c => { }) };
            switch (sp)
            {
                case Species.Cat:
                    return Concat(common,
                        S("Đi bộ", 1.2f, c => c.Speed = 1.6f), S("Đi bộ (nhịp sau)", 1.48f, c => c.Speed = 1.6f),
                        S("Chạy nảy", 1.2f, c => c.Speed = 3.4f), S("Chạy nảy (duỗi)", 1.34f, c => c.Speed = 3.4f),
                        S("Ngồi", 0.85f, c => c.PlayTrick(TrickKind.Sit)), Idle("Liếm chân", IdleAct.Groom, 0.95f), Idle("Rửa mặt", IdleAct.Groom, 1.8f),
                        Idle("Vươn vai", IdleAct.Stretch, 1.3f), Idle("Lăn ra đất", IdleAct.RollOver, 1.3f), S("Ngủ", 3f, c => c.Sleep = true),
                        S("Thủ: xù lông", 0.8f, c => c.SetGuard(1f)), Atk("Cào: giơ tay", AttackMotion.ClawSwipe, 0.36f, 0.24f), Atk("Cào: chém", AttackMotion.ClawSwipe, 0.36f, 0.36f),
                        Atk("Vồ: lắc mông", AttackMotion.Pounce, 0.5f, 0.3f), Atk("Vồ: bật", AttackMotion.Pounce, 0.5f, 0.42f), Atk("Vồ: chạm", AttackMotion.Pounce, 0.5f, 0.5f),
                        Atk("Gầm", AttackMotion.Roar, 0.7f, 0.72f), Atk("Mắt mèo thần", AttackMotion.Gaze, 0.5f, 0.5f), Atk("Xoay đuôi", AttackMotion.Spin, 0.42f, 0.62f, 0.4f));
                case Species.Tiger:
                    return Concat(common,
                        S("Đi bộ", 1.2f, c => c.Speed = 1.6f), S("Đi bộ (nhịp sau)", 1.6f, c => c.Speed = 1.6f),
                        S("Chạy", 1.2f, c => c.Speed = 3.4f), S("Chạy (duỗi)", 1.4f, c => c.Speed = 3.4f),
                        Idle("Ngồi", IdleAct.Sit, 1.3f), Idle("Ngó quanh", IdleAct.Pace, 0.9f), Idle("Vươn vai", IdleAct.Stretch, 1.3f), S("Ngủ", 3f, c => c.Sleep = true),
                        S("Thủ", 0.8f, c => c.SetGuard(1f)), Atk("Cào: giơ tay", AttackMotion.ClawSwipe, 0.42f, 0.27f), Atk("Cào: chém", AttackMotion.ClawSwipe, 0.42f, 0.42f),
                        Atk("Rình", AttackMotion.Stalk, 0.55f, 0.32f), Atk("Rình: bật lao", AttackMotion.Stalk, 0.55f, 0.48f), Atk("Vồ trúng", AttackMotion.Stalk, 0.55f, 0.56f),
                        Atk("Gầm: hít hơi", AttackMotion.Roar, 0.7f, 0.42f), Atk("Gầm", AttackMotion.Roar, 0.7f, 0.72f), Atk("Húc", AttackMotion.Tackle, 0.38f, 0.38f),
                        Atk("Cắn", AttackMotion.Bite, 0.7f, 0.7f), S("Ăn (xé)", 0.75f, c => c.PlayEat()));
                case Species.Sparrow:
                    return Concat(common,
                        S("Nhảy cóc: thụp", 1.3f, c => c.Speed = 1.6f), S("Nhảy cóc: bay ngắn", 1.47f, c => c.Speed = 1.6f),
                        S("Bay", 2f, c => { c.FlyWish = true; c.Speed = 1f; }), S("Bay: đập cánh", 2.05f, c => { c.FlyWish = true; c.Speed = 1f; }),
                        Idle("Rỉa lông", IdleAct.Preen, 0.65f), Idle("Hót", IdleAct.Sing, 1.3f), Idle("Mổ đất", IdleAct.PeckGround, 1.1f), Idle("Xòe cánh", IdleAct.SpreadWings, 1.3f),
                        S("Ngủ", 3f, c => c.Sleep = true), S("Thủ: cánh chắn", 0.8f, c => c.SetGuard(1f)),
                        Atk("Mổ: rụt cổ", AttackMotion.Peck, 0.3f, 0.18f), Atk("Mổ: phập", AttackMotion.Peck, 0.3f, 0.3f),
                        Atk("Đập cánh: giương", AttackMotion.WingBuffet, 0.45f, 0.3f), Atk("Đập cánh", AttackMotion.WingBuffet, 0.45f, 0.45f),
                        Atk("Phóng lông: vung", AttackMotion.FeatherVolley, 0.32f, 0.2f), Atk("Phóng lông", AttackMotion.FeatherVolley, 0.32f, 0.33f),
                        Atk("Bão cánh", AttackMotion.WingStorm, 0.4f, 0.55f, 0.4f), Atk("Lao móng", AttackMotion.TalonDive, 0.42f, 0.4f), Atk("Hót vang", AttackMotion.Roar, 0.7f, 0.72f));
                case Species.Snake:
                    return Concat(common,
                        S("Trườn", 1.2f, c => c.Speed = 1.6f), S("Trườn (nhịp sau)", 1.5f, c => c.Speed = 1.6f),
                        Idle("Đung đưa", IdleAct.Sway, 1f), Idle("Cuộn nghỉ", IdleAct.CoilRest, 1.3f), Idle("Phơi nắng", IdleAct.Sunbathe, 1.3f), S("Ngủ", 3f, c => c.Sleep = true),
                        S("Thủ: cuộn tròn", 0.8f, c => c.SetGuard(1f)), Atk("Mổ: rụt chữ S", AttackMotion.CoilStrike, 0.4f, 0.28f), Atk("Mổ: phóng", AttackMotion.CoilStrike, 0.4f, 0.4f),
                        Atk("Siết", AttackMotion.Constrict, 0.45f, 0.45f), Atk("Phun: ngửa cổ", AttackMotion.Spit, 0.45f, 0.3f), Atk("Phun", AttackMotion.Spit, 0.45f, 0.45f),
                        Atk("Nhìn hóa đá", AttackMotion.Gaze, 0.5f, 0.5f), Atk("Rít", AttackMotion.Roar, 0.7f, 0.72f), S("Nuốt mồi", 0.45f, c => c.PlayEat()),
                        S("Trò: ngồi ngoan", 0.85f, c => c.PlayTrick(TrickKind.Sit)), S("Trò: nhảy múa", 1.25f, c => c.PlayTrick(TrickKind.Dance)), Atk("Cắn", AttackMotion.Bite, 0.3f, 0.3f),
                        S("Kêu (rít nhẹ)", 0.4f, c => c.PlayCry()));
                default:   // rồng
                    return Concat(common,
                        S("Đi bộ", 1.3f, c => c.Speed = 1.6f), S("Đi bộ (nhịp sau)", 1.75f, c => c.Speed = 1.6f),
                        S("Bay", 2f, c => { c.FlyWish = true; c.Speed = 1f; }), S("Bay: đập cánh", 2.25f, c => { c.FlyWish = true; c.Speed = 1f; }),
                        Idle("Phả khói", IdleAct.SmokePuff, 1.3f), Idle("Xòe cánh", IdleAct.SpreadWings, 1.3f), Idle("Vươn vai", IdleAct.Stretch, 1.3f), S("Ngủ", 3f, c => c.Sleep = true),
                        S("Thủ: cánh ôm", 0.8f, c => c.SetGuard(1f)), Atk("Phun: hít vào", AttackMotion.Breath, 0.55f, 0.36f), Atk("Phun", AttackMotion.Breath, 0.55f, 0.62f, 0.3f),
                        Atk("Gầm: chồm lên", AttackMotion.Roar, 0.7f, 0.45f), Atk("Gầm", AttackMotion.Roar, 0.7f, 0.72f), Atk("Đập cánh", AttackMotion.WingBuffet, 0.45f, 0.46f),
                        Atk("Quất đuôi", AttackMotion.TailWhip, 0.5f, 0.56f), Atk("Đứng dậy", AttackMotion.BodySlam, 0.6f, 0.38f), Atk("Đập xuống", AttackMotion.BodySlam, 0.6f, 0.62f),
                        Atk("Cào", AttackMotion.ClawSwipe, 0.45f, 0.45f), Atk("Cắn", AttackMotion.Bite, 0.35f, 0.35f));
            }
        }

        private static Shot Emote(string name, PetEmote e, float at) => S(name, PetEmotes.Seconds(e) * at, c => c.PlayEmote(e));

        private static IEnumerable<Shot> NeedShots() => new List<Shot>
        {
            S("Vui: đi tung tăng", 1.25f, c => { c.Speed = 1.6f; c.Mood = new BodyMood { Bounce = 1f }; }),
            S("Buồn/mệt: đi lê", 1.25f, c => { c.Speed = 1.1f; c.Mood = new BodyMood { Slump = 1f }; }),
            Emote("Đói: bụng sôi", PetEmote.Rumble, 0.5f), Emote("Đói: liếm mép", PetEmote.LickLips, 0.5f),
            Emote("Buồn: thở dài", PetEmote.Sigh, 0.6f), Emote("Buồn: ngồi bệt", PetEmote.SadSit, 0.5f),
            Emote("Mệt: gà gật", PetEmote.NodOff, 0.65f), Emote("Mệt: nằm phịch", PetEmote.Flop, 0.5f),
            Emote("Dơ: gãi ngứa", PetEmote.Scratch, 0.5f), Emote("Dơ: lắc rũ bụi", PetEmote.ShakeOff, 0.5f),
            Emote("No nê", PetEmote.Content, 0.5f), Emote("Rình lắc mông", PetEmote.ButtWiggle, 0.5f),
            Emote("Vờn bóng: giơ chân", PetEmote.PawBat, 0.3f), Emote("Vờn bóng: khều", PetEmote.PawBat, 0.48f),
            Emote("Chóng mặt", PetEmote.Dizzy, 0.3f),
        };

        private static IEnumerable<Shot> Concat(List<Shot> a, params Shot[] b)
        {
            a.AddRange(b);
            return a;
        }

        // ---------------------------------------------------------------- xuất PLY

        private static void WritePly(string path, SculptMesh m, Vector3[] pos, Vector3[] nrm)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new System.Text.StringBuilder();
            sb.Append("ply\nformat ascii 1.0\nelement vertex ").Append(m.VertexCount)
              .Append("\nproperty float x\nproperty float y\nproperty float z\nproperty float nx\nproperty float ny\nproperty float nz\n")
              .Append("property uchar red\nproperty uchar green\nproperty uchar blue\nproperty uchar alpha\nproperty float s\nproperty float t\n")
              .Append("element face ").Append(m.TriangleCount).Append("\nproperty list uchar int vertex_indices\nend_header\n");
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = pos[i], n = nrm[i];
                Vector4 c = m.Colors[i], su = m.Surface[i];
                sb.Append(p.X.ToString("0.#####", inv)).Append(' ').Append(p.Y.ToString("0.#####", inv)).Append(' ').Append(p.Z.ToString("0.#####", inv)).Append(' ')
                  .Append(n.X.ToString("0.###", inv)).Append(' ').Append(n.Y.ToString("0.###", inv)).Append(' ').Append(n.Z.ToString("0.###", inv)).Append(' ')
                  .Append((int)(c.X * 255f + 0.5f)).Append(' ').Append((int)(c.Y * 255f + 0.5f)).Append(' ').Append((int)(c.Z * 255f + 0.5f)).Append(' ').Append((int)(c.W * 255f + 0.5f)).Append(' ')
                  .Append(su.X.ToString("0.##", inv)).Append(' ').Append(su.Y.ToString("0.##", inv)).Append('\n');
            }
            for (int t = 0; t < m.Triangles.Length; t += 3)
                sb.Append("3 ").Append(m.Triangles[t]).Append(' ').Append(m.Triangles[t + 1]).Append(' ').Append(m.Triangles[t + 2]).Append('\n');
            File.WriteAllText(path, sb.ToString());
        }

        private static float[] V(Vector3 v) => new[] { (float)Math.Round(v.X, 4), (float)Math.Round(v.Y, 4), (float)Math.Round(v.Z, 4) };
    }
}
