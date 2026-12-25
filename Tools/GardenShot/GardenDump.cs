using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using PawAI.Battle.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GardenShot
{
    /// <summary>Ghi cả cảnh vườn đang có theo dạng Tools/TowerPreview/engine.js đọc: lưới dùng chung chỉ ghi 1 lần, ảnh nào vật liệu cần thì xuất ảnh đó.</summary>
    public static class GardenDump
    {
        private static readonly HashSet<string> Done = new HashSet<string>();

        private static List<object> _base;
        private static string _baseName;

        /// <summary>`only` = phim: chỉ ghi vật này (vd hạt sáng của khung hình), cảnh vườn dùng lại từ lần ghi đủ gần nhất.</summary>
        public static void Write(string dir, string name, Vector3 shadowCenter, float shadowRange, float bloom, GameObject only = null)
        {
            Directory.CreateDirectory(dir);
            var meshes = new List<object>();
            var actors = new List<object>();
            var once = new Dictionary<string, (long at, int verts, long[] ia)>();
            int verts = 0, draws = 0;
            long tris = 0;
            using (var w = new BinaryWriter(new BufferedStream(File.Create(Path.Combine(dir, name + ".bin")), 1 << 20)))
            {
                if (only != null) Walk(only);
                else foreach (GameObject g in GameObject.Roots) Walk(g);

                void Walk(GameObject g)
                {
                    if (!g.activeSelf) return;
                    ActorModel a = g.GetComponent<ActorModel>();
                    if (!(a is null)) actors.Add(new { path = a.Path, height = a.Height, model = a.transform.World.Rows, tintLinear = new[] { 1f, 1f, 1f, 1f }, fur = (float[])null, ghost = (float[])null, floor = 0f, tex = (string)null, props = (object)null });
                    MeshFilter f = g.GetComponent<MeshFilter>();
                    MeshRenderer r = g.GetComponent<MeshRenderer>();
                    if (!(f is null) && !(r is null) && r.enabled && f.sharedMesh != null && f.sharedMesh.Verts.Count > 0) Mesh(g, f.sharedMesh, r);
                    foreach (Transform t in g.transform.Kids) Walk(t.gameObject);
                }

                void Mesh(GameObject g, Mesh m, Renderer r)
                {
                    Material first = r.sharedMaterial;
                    Color own = first != null && first.shader.name.StartsWith("Universal") && first.GetTexture("_BaseMap") == null ? first.color.linear : Color.white;   // khối cơ bản: màu nằm ở vật liệu
                    string key = m.GetInstanceID() + "|" + own.r + "|" + own.g + "|" + own.b;
                    if (!once.TryGetValue(key, out (long at, int verts, long[] ia) e))
                    {
                        long at = w.BaseStream.Position;
                        bool wind = m.Uv3.Count > 0;
                        for (int i = 0; i < m.Verts.Count; i++)
                        {
                            Vector3 p = m.Verts[i], q = i < m.Normals.Count ? m.Normals[i] : Vector3.up;
                            Color c = (i < m.Cols.Count ? m.Cols[i] : Color.white) * own;
                            Vector2 u = i < m.Uv0.Count ? m.Uv0[i] : default;
                            Vector4 x = wind ? m.Uv3[i] : i < m.Uv1.Count ? m.Uv1[i] : default;
                            w.Write(p.x); w.Write(p.y); w.Write(p.z);
                            w.Write(q.x); w.Write(q.y); w.Write(q.z);
                            w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a);
                            w.Write(u.x); w.Write(u.y);
                            w.Write(x.x); w.Write(x.y); w.Write(x.z); w.Write(x.w);
                        }
                        var ia = new long[m.subMeshCount];
                        for (int k = 0; k < ia.Length; k++)
                        {
                            ia[k] = w.BaseStream.Position;
                            foreach (int t in m.Subs[k]) w.Write(t);
                        }
                        once[key] = e = (at, m.Verts.Count, ia);
                    }
                    verts += e.verts;
                    for (int k = 0; k < m.subMeshCount; k++)
                    {
                        if (m.Subs[k].Count == 0) continue;
                        Material mat = r.sharedMaterials[Math.Min(k, r.sharedMaterials.Length - 1)];
                        if (mat == null) continue;
                        tris += m.Subs[k].Count / 3;
                        draws++;
                        string kind = Key(mat);
                        var props = new Dictionary<string, float[]>(mat.Props);
                        if (kind == "Model" || kind.StartsWith("Lit")) props["_BaseColor"] = kind != "Lit" ? new[] { mat.color.linear.r, mat.color.linear.g, mat.color.linear.b, 1f } : new[] { 1f, 1f, 1f, 1f };
                        if (r.Block != null) foreach (KeyValuePair<int, float[]> kv in r.Block.Props) props[Shader.Names[kv.Key]] = kv.Value;
                        var texs = new Dictionary<string, string>();
                        foreach (KeyValuePair<string, Texture> kv in mat.Textures)
                            if (kv.Value is Texture2D x) texs[kv.Key] = Export(dir, x);
                        meshes.Add(new
                        {
                            name = r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ? "Hidden" + g.name : g.name, e.at, e.verts, cast = r.shadowCastingMode != ShadowCastingMode.Off,
                            subs = new[] { new { mat = kind, at = e.ia[k], count = m.Subs[k].Count } }, props, texs, model = g.transform.World.Rows, bin = only != null ? name : "",
                        });
                    }
                }
            }
            Light sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            Camera cam = Camera.main;
            var o = new Dictionary<string, object>
            {
                ["look"] = new
                {
                    toSun = V(-sun.transform.forward), sun = C(sun.color.linear * sun.intensity), shadow = sun.shadowStrength,
                    ambSky = C(RenderSettings.ambientSkyColor.linear), ambSide = C(RenderSettings.ambientEquatorColor.linear), ambGround = C(RenderSettings.ambientGroundColor.linear),
                    fog = C(RenderSettings.fogColor.linear), fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance, bloom, saturation = GardenProgram.Saturation,
                    globals = Shader.Globals, mats = new Dictionary<string, object>(), texs = Shader.GlobalTex.Where(k => k.Value is Texture2D).ToDictionary(k => k.Key, k => Export(dir, (Texture2D)k.Value)),
                    lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Point && l.enabled && l.intensity > 0.01f)
                                       .Select(l => new { at = V(l.transform.position), color = C(l.color.linear * l.intensity), l.range }).ToArray(),
                },
                ["far"] = cam.farClipPlane, ["time"] = Time.time, ["shadowCenter"] = V(shadowCenter), ["shadowRange"] = shadowRange, ["actors"] = actors, ["meshes"] = meshes,
                ["cams"] = new Dictionary<string, object> { ["main"] = new { eye = V(cam.transform.position), look = V(cam.transform.position + cam.transform.forward * 10f), fov = cam.fieldOfView } },
            };
            if (only != null)
            {
                meshes.InsertRange(0, _base);
                o["main"] = _baseName;
            }
            else
            {
                _base = new List<object>(meshes);
                _baseName = name;
            }
            File.WriteAllText(Path.Combine(dir, name + ".json"), JsonConvert.SerializeObject(o));
            if (only == null) Console.WriteLine(name + ": " + verts + " đỉnh, " + tris + " tam giác, " + draws + " lượt vẽ (chưa gộp lô), " + once.Count + " lưới khác nhau");
        }

        private static string Key(Material m)
        {
            switch (m.shader.name)
            {
                case "PawAI/Terrain": return "Terrain";
                case "PawAI/Model": return "Model";
                case "PawAI/Foliage": return "Foliage";
                case "PawAI/Grass": return "Grass";
                case "PawAI/Water": return "Water";
                case "PawAI/SunShaft": return "SunShaft";
                case "PawAI/Koi": return "Koi";
                case "PawAI/Mist": return "Mist";
                case "PawAI/Critter": return "Critter";
                case "PawAI/GlowAdd": return "Fx";
                case "PawAI/Sky": return m == PawAI.Garden.View.SceneryUnity.CloudMat ? "Cloud" : m == PawAI.Garden.View.SceneryUnity.MountainMat ? "Ridge" : "Sky";
                case "PawAI/Scenery": return "Garden";
                case "Universal Render Pipeline/Unlit": return "Unlit";
                default: return m.shader.name.StartsWith("PawAI/") ? throw new NotSupportedException("chưa biết vẽ " + m.shader.name) : m.GetTexture("_BaseMap") != null ? "LitTex" : "Lit";
            }
        }

        /// <summary>Ảnh dựng bằng code: xuất điểm ảnh ra tex_&lt;tên&gt;.bin; ảnh file trong Resources: engine.js tự nạp.</summary>
        private static string Export(string dir, Texture2D t)
        {
            if (t.name.StartsWith("file:") || t.Pixels == null) return t.name;
            string name = t.name.Length > 0 ? t.name : "Tex" + t.GetInstanceID();
            string key = t.Linear ? "raw:" + name : name;   // engine.js: "raw:" = không giải mã sRGB
            if (!Done.Add(dir + "|" + name)) return key;
            using var b = new BinaryWriter(File.Create(Path.Combine(dir, "tex_" + name + ".bin")));
            b.Write(t.width);
            b.Write(t.height);
            foreach (Color32 c in t.Pixels) { b.Write(c.r); b.Write(c.g); b.Write(c.b); b.Write(c.a); }
            return key;
        }

        private static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] C(Color c) => new[] { c.r, c.g, c.b, 1f };
    }
}
