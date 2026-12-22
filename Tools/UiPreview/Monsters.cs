using System;
using System.IO;
using System.Linq;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Soi riêng quái dựng bằng code (MonsterSculpt): mỗi con 1 ảnh, 4 góc nhìn × dáng (đứng, lấy đà, lao / đập, choáng) trên nền trơn.</summary>
    public static partial class Program
    {
        private static void Monsters()
        {
            Monster("mon_boar", MonsterKind.Boar, 0);
            Monster("mon_boar2", MonsterKind.Boar, 2);
            Monster("mon_chief", MonsterKind.BoarChief, 0);
            Monster("mon_golem", MonsterKind.CrystalGolem, 0);
            Monster("mon_stone", MonsterKind.StoneGolem, 2);
            Monster("mon_lava", MonsterKind.StoneGolem, 3);
            foreach (int f in new[] { 24, 34, 47, 60, 64, 67, 70, 80, 90, 100 }) Villain("mon_villain" + f, f);
        }

        /// <summary>Bé nhiễm bóng của 1 tầng: 4 góc nhìn (trước, ngang, sau) + 1 lần gai dựng đứng.</summary>
        private static void Villain(string name, int floor)
        {
            if (!Want(name)) return;
            Transform root = Clear();
            TowerFloor f = TowerBook.Get(floor);
            float gap = 1.75f;
            for (int i = 0; i < 4; i++)
            {
                HunterView v = HunterView.Create(root, FoeDna(f), Look(f.Stage, f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)f.Element : AdultForm.None), AccessoryKind.None);
                VillainSpikes thorns = VillainLook.Apply(v, f.Boss);
                float a = new[] { 150f, 78f, 25f, 105f }[i] * Mathf.Deg2Rad;
                v.Snap((i % 2 - 0.5f) * gap * 1.25f, (i / 2 - 0.5f) * -gap * 1.1f, Mathf.Sin(a), Mathf.Cos(a));
                ((Component)v.Avatar).transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                if (thorns == null) Console.WriteLine(name + ": không có gai");
                else if (i == 3) thorns.Raise = 1f;
                UiDump.Run(0.7f);
            }
            Shoot(name, gap, 0.45f);
        }

        private static Transform Clear()
        {
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            Transform root = new GameObject("Stand").transform;
            Prim(root, new Vector3(0f, -0.06f, 0f), new Vector3(60f, 0.1f, 60f), new Color(0.42f, 0.45f, 0.5f));
            return root;
        }

        private static void Monster(string name, MonsterKind kind, int region)
        {
            if (!Want(name)) return;
            Transform root = Clear();
            MonsterDef d = MonsterBook.Get(kind);
            float s = d.Size, gap = s * 4.6f;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var mesh = MonsterSculpt.MeshFor(kind, region);
            if (mesh != null) Console.WriteLine(name + ": " + mesh.VertexCount + " đỉnh, " + mesh.TriangleCount + " tam giác, dựng " + watch.ElapsedMilliseconds + " ms");
            float[] yaw = { -60f, 15f, -150f, -20f };
            for (int i = 0; i < 4; i++)
            {
                var m = new HuntMonster { Id = i, Kind = kind, Def = d, Hp = 1f, MaxHp = 1f, Size = s, X = (i % 2 - 0.5f) * gap, Y = (i / 2 - 0.5f) * -gap * 1.15f };
                float a = yaw[i] * Mathf.Deg2Rad;
                m.FaceX = Mathf.Cos(a);
                m.FaceY = Mathf.Sin(a);
                MonsterView v = MonsterView.Create(root, m, region);
                for (int k = 0; k < 40; k++) v.Tick(1f / 60f);
                if (i == 3)
                {
                    m.Phase = MonsterPhase.Windup;
                    m.Attack = d.Primary;
                    m.WindupLeft01 = 0.15f;
                    v.Tick(1f / 60f);
                }
            }
            Shoot(name, gap, s * 0.9f);
        }

        /// <summary>Đèn + máy quay của bàn soi rồi ghi cảnh.</summary>
        private static void Shoot(string name, float gap, float lookY)
        {
            RenderSettings.fogColor = new Color(0.36f, 0.4f, 0.46f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 120f;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.27f, 0.25f);
            Light sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First();
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-0.5f, -1f, 0.55f));
            Camera cam = Camera.main;
            cam.fieldOfView = 30f;
            cam.transform.position = new Vector3(0f, gap * 1.35f, -gap * 2.9f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, lookY, 0f) - cam.transform.position);
            SceneDump.Write(Path.Combine(_out, "3d"), name, Vector3.zero, gap * 2f);
        }

        private static void Prim(Transform p, Vector3 at, Vector3 size, Color c) => PawAI.Core.Unity.Prim.Make(PrimitiveType.Cube, p, at, size, c, smoothness: 0f);
    }
}
