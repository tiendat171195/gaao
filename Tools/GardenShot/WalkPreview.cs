using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PawAI.Battle.View;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Walk.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenShot
{
/// <summary>
/// Chụp cảnh ĐI DẠO (23/12): đúng WalkWorld + WalkSkyView + WalkCamera của game. Tên cảnh: w&lt;đoạn đường&gt;_&lt;mét&gt;[l|r]@&lt;giờ&gt;, vd w0_12@9,
/// w1_30l@17 (l / r = người chơi kéo nhìn sang trái / phải 75 độ). Gọi: tham số -walk.
/// </summary>
internal static class WalkPreview
{
    public static int Run(string[] args)
    {
        var stage = new GameObject("WalkStage");
        stage.transform.position = new Vector3(3000f, 0f, 0f);   // như game
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadowStrength = 0.7f;
        sun.shadows = LightShadows.Soft;
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.fieldOfView = 52f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 420f;
        Camera.main = cam;
        RenderSettings.fog = true;
        WalkWorld.Prepared prep = WalkWorld.Prepare(WalkRoute.HillsAndStream, WalkWorld.AvailableModels());
        WalkWorld world = WalkWorld.Spawn(stage.transform, prep);
        WalkMap map = prep.Scene.Map;
        var cat = new GameObject("Pet").AddComponent<ActorModel>();
        cat.Path = "Pets/Species/Cat_Teen";
        cat.Height = 0.62f;
        cat.transform.SetParent(stage.transform, false);
        foreach (string a in args.Skip(2))
        {
            if (a.StartsWith("-")) continue;
            string[] p = a.Split('@');
            string name = p[0].Substring(1);
            float drag = name.EndsWith("l") ? -75f : name.EndsWith("r") ? 75f : 0f;
            string[] es = name.TrimEnd('l', 'r').Split('_');
            WalkEdge edge = map.Edges[int.Parse(es[0])];
            NVec2 at = edge.Point(float.Parse(es[1], CultureInfo.InvariantCulture), out NVec2 dir);
            var feet = new Vector3(at.X, map.Height(at.X, at.Y), at.Y);
            cat.transform.localPosition = feet;
            cat.transform.localRotation = Quaternion.LookRotation(new Vector3(dir.X, 0f, dir.Y));
            var cycle = new DayCycle(() => DateTime.Now) { DebugHour = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 12f };
            var old = stage.GetComponentsInChildren<WalkSkyView>(true).FirstOrDefault();
            if (old != null) old.gameObject.SetActive(false);
            WalkSkyView sky = WalkSkyView.Create(stage.transform, prep.Scene, cam, cycle, null, () => cat.transform.position, () => 0.6f);
            var rig = new WalkCamera((x, z) => map.Height(x, z));
            rig.Snap(feet, new Vector2(dir.X, dir.Y));
            if (drag != 0f)
            {
                rig.Drag(drag / 0.32f, 0f);
                for (int i = 0; i < 80; i++) rig.Tick(feet, new Vector2(dir.X, dir.Y), WalkShot.Follow, feet, 1f / 30f);
            }
            cam.transform.position = stage.transform.TransformPoint(rig.Position);
            cam.transform.rotation = Quaternion.LookRotation(stage.transform.TransformPoint(rig.LookPoint) - cam.transform.position);
            world.Refresh(cam);
            Shader.SetGlobalVector("_PawAIPet", new Vector4(feet.x + 3000f, feet.y, feet.z, 0.55f));
            Shader.SetGlobalVector("_PawAISee", new Vector4(feet.x + 3000f, feet.y + 0.3f, feet.z, GardenScenery.SeeRadius));
            Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
            UnityEngine.Random.InitState(11);
            for (int i = 0; i < 30 * 5; i++)
            {
                Time.deltaTime = 1f / 30f;
                Time.time += Time.deltaTime;
                foreach (MonoBehaviour m in stage.GetComponentsInChildren<MonoBehaviour>(false)) if (m.enabled) m.Tick();
            }
            GardenProgram.Saturation = Mathf.Lerp(8f, -4f, sky.Night);
            GardenDump.Write(args[1], a, cat.transform.position + stage.transform.forward * 0f, 24f, 0.35f);
        }
        return 0;
    }
}
}
