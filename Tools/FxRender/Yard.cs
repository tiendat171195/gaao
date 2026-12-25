using System;
using System.IO;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using Random = UnityEngine.Random;

namespace PawAI.Garden.View
{
    /// <summary>Mặt đất vườn thật (GardenTerrain) cho hiệu ứng cần độ cao.</summary>
    public static class GardenGround
    {
        public static readonly GardenTerrain Terrain = new GardenTerrain(GardenLayout.CreateDefault());
        public static float Height(Vector3 p) => Terrain.HeightAt(new NVec2(p.x, p.z));
    }
}

namespace FxRender
{
    /// <summary>
    /// Sân sau (26/12): chạy đúng ArenaGateFx trên nền Blender (Tools/Blender/yard_film.py ghi `nền_0000.bin` + góc máy), thêm rơm bay / phun lửa lúc bé
    /// chơi với hình nộm. Rơm + lửa chép theo GardenHabits.Dummy / SkillShow (lớp đó cần NavMesh nên không biên dịch ở đây).
    /// tham số: &lt;thư mục ra&gt; yard &lt;thư mục nền&gt; &lt;tên&gt; &lt;số khung&gt; &lt;fps&gt; &lt;w&gt; &lt;h&gt; &lt;fov&gt; ex ey ez tx ty tz [claw|fire giây bắt đầu, chân trước x y z]
    /// </summary>
    internal static class Yard
    {
        public static int Run(string[] a, GlowFx g, Mesh mesh, Atlas atlas, Transform cam, Action late)
        {
            string src = a[2], name = a[3];
            int frames = int.Parse(a[4]), w = int.Parse(a[6]), h = int.Parse(a[7]);
            float fps = float.Parse(a[5]), fov = float.Parse(a[8]);
            Vector3 At(int i) => new Vector3(float.Parse(a[i]), float.Parse(a[i + 1]), float.Parse(a[i + 2]));
            Vector3 eye = At(9), to = At(12);
            string act = a.Length > 15 ? a[15] : "";
            float start = act != "" ? float.Parse(a[16]) : 0f;
            cam.position = eye;
            cam.rotation = Quaternion.LookRotation(to - eye, Vector3.up);
            GardenZone yard = GardenLayout.CreateDefault().Get(ZoneType.TrainingGround);
            NVec2 gate = yard.Center + GardenSpots.ArenaGateOffset, dummy = GardenSpots.Dummy(yard);
            var front = new GameObject("front").transform;
            front.position = new Vector3(gate.X, GardenGround.Terrain.HeightAt(gate), gate.Y);
            ArenaGateFx fx = ArenaGateFx.Create(front, GardenSpots.ArenaGateScale);
            fx.transform.position = front.position;
            var fxMesh = ((GlowFx)typeof(ArenaGateFx).GetField("_g", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(fx));
            var fm = fxMesh.gameObject.GetComponent<MeshFilter>().sharedMesh;
            var fl = typeof(GlowFx).GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector3 belly = new Vector3(dummy.X, GardenGround.Terrain.HeightAt(dummy) + 0.55f, dummy.Y), mouth = act != "" ? At(17) : belly;
            Vector3 dir = belly - mouth;
            dir.y = 0f;
            dir = dir.normalized;
            Random.InitState(5);
            const float Dt = 1f / 60f;
            float t = -3f, acc = 0f;
            int hits = 0;
            for (int k = 0; k < frames;)
            {
                Time.deltaTime = Dt;
                fx.Step(Dt);
                float p = t - start;
                if (act == "claw" && p < 3.06f && p >= 0.55f + hits * 0.278f)
                {
                    hits++;
                    Puff(g, belly - dir * 0.16f + Vector3.up * Random.Range(-0.12f, 0.1f), dir * -1f, 4);
                }
                if (act == "fire") Fire(g, p, mouth, belly, dir, ref acc, ref hits);
                fl.Invoke(fxMesh, null);
                late();
                t += Dt;
                if (t + 1e-4f < k / fps) continue;
                var r = new Renderer(w, h);
                r.SetCamera(cam, fov);
                string bg = Path.Combine(src, name + "_" + k.ToString("0000") + ".bin");
                r.LoadBackdrop(File.Exists(bg) ? bg : Path.Combine(src, name + "_0000.bin"));
                r.DrawMesh(fm, atlas);
                r.DrawMesh(mesh, atlas);
                var px = r.Finish(0.45f, false);
                FxPreview.Png.Write(Path.Combine(a[0], name + "_" + k.ToString("0000") + ".png"), w, h, (x, y) => px[y * w + x]);
                k++;
            }
            Console.WriteLine("YARD_OK " + name + " " + frames);
            return 0;
        }

        private static void Puff(GlowFx g, Vector3 at, Vector3 dir, int count)
        {
            var straw = new Color(0.9f, 0.74f, 0.36f);
            var dark = new Color(0.62f, 0.45f, 0.2f);
            for (int i = 0; i < count; i++)
                g.Emit(new Glow
                {
                    Pos = at + GlowFx.RandomDirection() * 0.07f, Vel = dir * Random.Range(0.5f, 1.4f) + GlowFx.RandomDirection() * 0.6f + Vector3.up * Random.Range(0.6f, 1.5f),
                    Color = Color.Lerp(straw, dark, Random.value), EndColor = dark, Size = 0.035f, EndSize = 0.025f, Life = Random.Range(0.55f, 0.9f), Gravity = 4.5f, Drag = 0.8f,
                    Stretch = 3.5f, Shape = GlowShape.Dot, Facing = GlowFacing.Velocity, Opacity = 0.95f,
                });
        }

        /// <summary>"Vuốt Lửa" (mèo hệ Lửa, 3 nhát) như SkillShow: nói tên chiêu 0,8 s, tụ sáng ở móng, rồi vệt móng lửa vào bụng hình nộm.</summary>
        private static void Fire(GlowFx g, float p, Vector3 paw, Vector3 belly, Vector3 fwd, ref float acc, ref int hits)
        {
            Color core = new Color(3f, 2.05f, 0.8f), main = new Color(2.4f, 0.72f, 0.1f), edge = new Color(1.1f, 0.16f, 0.03f);
            const float Name = 0.8f, Hit = Name + 0.35f * 1.25f;
            if (p > Name && p < Hit)
                for (acc += 40f / 60f; acc >= 1f; acc--)
                {
                    Vector3 d = GlowFx.RandomDirection();
                    g.Emit(new Glow { Pos = paw + d * 0.4f, Vel = d * -1.8f, Color = GlowFx.Hdr(main, 0.8f), EndColor = core, Size = 0.05f, EndSize = 0.1f, Life = 0.22f, FadeIn = 0.3f });
                }
            if (p >= Hit && hits == 0)
            {
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 o = right * (0.1f * k);
                    g.Beam(belly + Vector3.up * 0.35f - right * 0.3f + o, belly - Vector3.up * 0.2f + right * 0.3f + o, main, 0.09f, 0.3f);
                    g.Beam(belly + Vector3.up * 0.35f - right * 0.3f + o, belly - Vector3.up * 0.2f + right * 0.3f + o, core, 0.03f, 0.25f);
                }
                g.Burst(belly, core, 10, 3f, 0.05f, 0.35f, edge, 3f, 1.5f, true);
                hits = 1;
                Puff(g, belly, fwd * -1f, 12);
                g.Flash(belly, core, 0.5f, 0.12f);
            }
            else if (hits > 0 && hits < 3 && p - Hit >= hits * 0.16f)
            {
                hits++;
                Puff(g, belly, fwd * -1f, 4);
                g.Burst(belly, core, 5, 2.2f, 0.05f, 0.3f, edge, 3f, 1.5f, true);
            }
        }
    }
}
