using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using PawAI.Pet;

namespace PetPreview
{
    /// <summary>
    /// "gait": [tốc độ, …] = đo độ dẻo của dáng đi (26/12, Dat: "child và teen hiện tại còn hơi cứng"): mỗi khớp vung bao nhiêu độ trong 1 nhịp bước đều,
    /// thân nhún bao nhiêu mm. Khớp gần như đứng im = nhìn cứng như gỗ.
    /// </summary>
    internal static class Gait
    {
        public static void Measure(string mesh, JObject scene)
        {
            var f = (JObject)scene["film"];
            foreach (JToken sp in (JArray)scene["gait"])
            {
                Film.Actor a = Film.Cast(mesh, f);
                float v = (float)sp, dt = 1f / 60f;
                CreatureRig rig = a.Cm.Rig;
                string[] turn = { "body", "waist", "chest", "neck", "head", "leg_fl", "leg_fl_lower", "leg_fl_foot", "leg_bl", "leg_bl_lower", "leg_bl_hock", "leg_bl_foot", "tail_0", "tail_2", "tail_4", "ear_l" };
                var hist = turn.ToDictionary(k => k, k => new List<Vector3>());
                var hip = new List<float>();
                var neck = new List<float>();
                var swing = new List<int>();
                for (int i = 0; i < 480; i++)
                {
                    a.Pos += new Vector3(0f, 0f, v * dt);
                    a.Cm.Speed = v;
                    a.Cm.Place(a.Pos, 0f);
                    a.Cm.Update(dt);
                    if (i < 240) continue;
                    foreach (string b in turn)
                    {
                        int k = rig[b];
                        if (k >= 0) hist[b].Add(Angles(b.StartsWith("leg") || b.StartsWith("tail") || b.StartsWith("ear") ? rig.Local[k] : rig.WorldRot[k]));
                    }
                    if (scene["trace"] != null && i < 240 + 40)   // soi từng khung 1 chân: góc 3 khớp + chỗ bàn chân (mm)
                    {
                        string l = (string)scene["trace"];
                        float Deg(string b) => 2f * MathF.Acos(Math.Min(1f, MathF.Abs(rig.Local[rig[b]].W))) * 180f / MathF.PI;
                        Vector3 paw = a.Cm.ToWorld(rig.WorldPos[rig[l + "_foot"]]) - a.Pos;
                        Console.WriteLine($"   {i,3} vai {Deg(l):0} khuỷu {Deg(l + "_lower"):0} cổ chân {Deg(l + "_foot"):0}  bàn ({paw.X * 1000f:0} {paw.Y * 1000f:0} {paw.Z * 1000f:0})  hướng bàn {Angles(rig.WorldRot[rig[l + "_foot"]]):0}");
                    }
                    hip.Add(a.Cm.ToWorld(rig.WorldPos[rig["body"]]).Y * 1000f);
                    neck.Add(a.Cm.ToWorld(rig.WorldPos[rig["chest"]]).Y * 1000f);
                }
                Console.WriteLine($"{(string)scene["name"],-14} {v:0.00} m/s  {((QuadMotion)a.Cm).StepHz:0.0} bước/s  hông nhún {hip.Max() - hip.Min():0.0} mm  vai nhún {neck.Max() - neck.Min():0.0} mm");
                Console.WriteLine("     " + string.Join("  ", turn.Where(b => hist[b].Count > 0).Select(b => b.Replace("leg_", "").Replace("lower", "lo") + " " + Range(hist[b]))));
            }
        }

        private static string Range(List<Vector3> h) =>
            (h.Max(x => x.X) - h.Min(x => x.X)).ToString("0") + "/" + (h.Max(x => x.Y) - h.Min(x => x.Y)).ToString("0") + "/" + (h.Max(x => x.Z) - h.Min(x => x.Z)).ToString("0");

        /// <summary>Gật / quay / nghiêng (độ).</summary>
        private static Vector3 Angles(Quaternion q)
        {
            Vector3 z = MotionMath.Rotate(q, Vector3.UnitZ), y = MotionMath.Rotate(q, Vector3.UnitY), x = MotionMath.Rotate(q, Vector3.UnitX);
            return new Vector3(-MathF.Asin(Math.Clamp(z.Y, -1f, 1f)), MathF.Atan2(z.X, z.Z), MathF.Atan2(x.Y, y.Y)) * (180f / MathF.PI);
        }
    }
}
