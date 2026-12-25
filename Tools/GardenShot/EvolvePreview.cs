using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace GardenShot
{
    /// <summary>
    /// Lễ tiến hóa giữa vườn thật: chạy đúng mã EvolutionReadyFx + EvolutionCeremonyFx + GardenCamera, mỗi khung ghi riêng lưới hạt sáng.
    /// -evolve=cao trước:cao sau:hệ:giây chờ:các mốc giây ("0-10/0.5" = mỗi nửa giây, hoặc "1,4,7.6"). Mốc âm = lúc còn vòng sáng chờ.
    /// Kèm evolve_frames.json (bé sáng bao nhiêu, đã lớn chưa, đứng đâu) để ghép mèo của Tools/PetPreview vào.
    /// </summary>
    public static class EvolvePreview
    {
        public static void Run(string dir, string name, string spec, GameObject garden, Camera cam, GardenLayout layout, Component cat)
        {
            float F(string x) => float.Parse(x, CultureInfo.InvariantCulture);
            string[] p = spec.Split(':');
            float before = F(p[0]), after = F(p[1]), wait = F(p[3]);
            var form = (AdultForm)Enum.Parse(typeof(AdultForm), p[2]);
            var at = new List<float>();
            if (p[4].Contains('/'))
            {
                string[] q = p[4].Split('/');
                int cut = q[0].IndexOf('-', 1);
                for (float t = F(q[0].Substring(0, cut)); t <= F(q[0].Substring(cut + 1)) + 1e-3f; t += F(q[1])) at.Add(t);
            }
            else foreach (string x in p[4].Split(',')) at.Add(F(x));

            cat.gameObject.SetActive(false);
            GardenDump.Write(dir, name, cat.transform.position, 9f, 0.6f);
            var pet = new GameObject("EvolvePet");
            pet.transform.SetParent(garden.transform, false);
            pet.transform.position = cat.transform.position;
            SkinnedMeshRenderer body = pet.AddComponent<SkinnedMeshRenderer>();
            body.ActorHeight = before;
            GardenCamera eye = cam.gameObject.AddComponent<GardenCamera>();
            eye.Init(cam, pet.transform, layout);
            EvolutionReadyFx ready = EvolutionReadyFx.Attach(pet);
            ready.Set(true, form);
            var clock = new EvolutionCeremony();
            EvolutionCeremonyFx fx = null;
            var frames = new List<object>();
            const float dt = 1f / 60f;
            int next = 0;
            for (float t = -wait; next < at.Count && t < 14f; t += dt)
            {
                Time.deltaTime = Time.unscaledDeltaTime = dt;
                Time.time += dt;
                if (t >= 0f && fx == null)
                {
                    ready.Set(false, form);
                    clock.Start();
                    fx = EvolutionCeremonyFx.Attach(pet);
                    fx.Begin(form != AdultForm.None && after > 1f, form);
                }
                if (clock.Running)
                {
                    CeremonyStep step = clock.Tick(dt);
                    if (step == CeremonyStep.Evolve) body.ActorHeight = after;
                    fx.Step(clock, dt);
                    if (step == CeremonyStep.Done) fx.End();
                }
                eye.Tick();
                foreach (MonoBehaviour m in garden.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled && (m is GlowFx || m is EvolutionReadyFx)) m.Tick();
                if (t + dt * 0.5f < at[next]) continue;
                string part = name + "_" + next.ToString("0000");
                var light = new GameObject("Frame");
                foreach (GlowFx g in garden.GetComponentsInChildren<GlowFx>(false)) g.transform.SetParent(light.transform, true);
                GardenDump.Write(dir, part, pet.transform.position, 9f, 0.6f, light);
                while (light.transform.childCount > 0) light.transform.GetChild(0).SetParent(garden.transform, true);
                UnityEngine.Object.Destroy(light);
                Vector3 o = pet.transform.position;
                frames.Add(new { part, t, light = fx != null && clock.Running ? fx.Light : t < 0f ? 0.1f + 0.1f * (0.5f + 0.5f * (float)Math.Sin(Time.time * 1.9f)) : 0f, evolved = t >= EvolutionCeremony.EvolveAt,
                                 at = new[] { o.x, o.y, o.z }, eye = new[] { cam.transform.position.x, cam.transform.position.y, cam.transform.position.z } });
                next++;
            }
            File.WriteAllText(Path.Combine(dir, name + "_frames.json"), JsonConvert.SerializeObject(frames));
            Console.WriteLine(name + ": " + frames.Count + " khung lễ tiến hóa");
        }
    }
}
