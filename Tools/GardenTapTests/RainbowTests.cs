using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;

namespace GardenTapTests
{
    /// <summary>
    /// Dat 27/12: "cầu vồng đang zoom theo xa gần, sửa lại cố định theo vườn". Vẽ cầu vồng bằng mã thật ở mọi mức zoom / xoay / nghiêng / kéo của GardenCamera
    /// rồi so từng đỉnh lưới: phải trùng nhau tuyệt đối.
    /// </summary>
    public class RainbowTests
    {
        private static Vector3[] Shape(GardenRainbow bow, GlowFx fx, Vector3 eye)
        {
            bow.Draw(fx, 0.5f, eye, 0f);   // hiện một nửa: chưa có đốm lấp lánh (đốm luôn quay về máy quay)
            fx.Tick();
            Vector3[] v = fx.GetComponent<MeshFilter>().sharedMesh.Verts.ToArray();
            Assert.AreEqual(RainbowArc.Along * RainbowArc.Across, v.Length);
            return v;
        }

        [Test]
        public void Rainbow_StaysPut_WhenCameraZoomsTurnsAndPans()
        {
            Camera before = Camera.main;
            try
            {
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.fieldOfView = 40f;
                Camera.main = cam;
                var bow = new GardenRainbow();
                GlowFx fx = GlowFx.Create(new GameObject("Weather").transform, 200);
                var orbit = new CameraOrbitConfig();
                Vector3[] first = null;
                Vector3 top = bow.Top;
                var eyes = new List<Vector3>();
                foreach (float dist in new[] { orbit.MinDistance, orbit.DefaultDistance, orbit.MaxDistance })
                    foreach (float yaw in new[] { 0f, 70f, 180f })
                        foreach (float pitch in new[] { orbit.MinPitch, orbit.MaxPitch })
                            foreach (Vector3 focus in new[] { new Vector3(0f, 0f, -2.5f), new Vector3(6f, 0f, 1f) })
                            {
                                Quaternion r = Quaternion.Euler(pitch, yaw, 0f);
                                cam.transform.rotation = r;
                                cam.transform.position = focus + Vector3.up * 0.5f - r * Vector3.forward * dist;
                                eyes.Add(cam.transform.position);
                                Vector3[] now = Shape(bow, fx, cam.transform.position);
                                first ??= now;
                                for (int i = 0; i < now.Length; i++) Assert.AreEqual(0f, (now[i] - first[i]).magnitude, 1e-5f, "zoom " + dist + " xoay " + yaw + " nghiêng " + pitch);
                                Assert.AreEqual(0f, (bow.Top - top).magnitude, 1e-5f, "bé vẫn ngước nhìn đúng 1 chỗ");
                            }
                Assert.Greater(eyes.Distinct().Count(), 30, "máy quay có đổi chỗ thật");
            }
            finally
            {
                Camera.main = before;
            }
        }
    }
}
