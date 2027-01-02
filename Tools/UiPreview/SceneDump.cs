using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using PawAI.Battle.View;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace UiPreview
{
    /// <summary>Ghi cả cảnh 3D đang có (lưới, vật liệu, đèn, sương, biến shader, máy quay, nhân vật) theo dạng Tools/TowerPreview/engine.js đọc được.</summary>
    public static class SceneDump
    {
        public static void Write(string dir, string name, Vector3 shadowCenter, float shadowRange = 15f)
        {
            Directory.CreateDirectory(dir);
            Textures(dir);
            var meshes = new List<object>();
            var actors = new List<object>();
            int verts = 0, tris = 0, draws = 0;
            using (var w = new BinaryWriter(File.Create(Path.Combine(dir, name + ".bin"))))
            {
                foreach (GameObject g in GameObject.Roots) Walk(g);

                void Walk(GameObject g)
                {
                    if (!g.activeSelf) return;
                    bool seen = (Camera.main.cullingMask >> g.layer & 1) != 0;   // hoạt cảnh cận mặt: máy chỉ vẽ 1 layer
                    ActorModel a = g.GetComponent<ActorModel>();
                    if (seen && !(a is null) && a.Path != null) actors.Add(Actor(a));
                    PawAI.Pet.View.SpeciesAvatar live = g.GetComponent<PawAI.Pet.View.SpeciesAvatar>();
                    if (seen && !(live is null) && live.Live != null)   // mèo thật: da + các lớp lông theo dáng lúc này
                    {
                        PetPreview.Film.Actor cat = live.Live;
                        PetPreview.Film.Shot s = PetPreview.Film.Take(cat, Time.time);
                        Quaternion q = g.transform.rotation;
                        System.Numerics.Quaternion h = new System.Numerics.Quaternion(q.x, q.y, q.z, q.w) * s.Head;
                        cat.D.Props = new Dictionary<string, float[]>(cat.D.Props) { ["_Close"] = new[] { s.Shut }, ["_EyeTurn"] = new[] { h.X, h.Y, h.Z, h.W }, ["_EyeGlow"] = new[] { cat.EyeGlow0 + 2.2f * cat.Cm.EyeGlow } };
                        if (!File.Exists(Path.Combine(dir, "tex_FurNoise.bin"))) PetPreview.PetPreviewProgram.WriteStrands(dir);
                        foreach (object part in PetPreview.PetPreviewProgram.Write(w, cat.File, cat.M, cat.D, s.P, s.N, s.C, live.Sway, g.transform.World.Rows, s.HeadAt, s.WhiskL, s.WhiskR)) meshes.Add(part);
                    }
                    MeshFilter f = g.GetComponent<MeshFilter>();
                    MeshRenderer r = g.GetComponent<MeshRenderer>();
                    if (seen && !(f is null) && !(r is null) && r.enabled && f.sharedMesh != null && f.sharedMesh.vertexCount > 0)
                    {
                        if (f.sharedMesh.Actor is null) Mesh(g, f.sharedMesh, r, f.sharedMesh.Verts, f.sharedMesh.Normals, g.transform.World.Rows);
                        else actors.Add(Ghost(g, f.sharedMesh, r));
                    }
                    SkinnedMeshRenderer skin = g.GetComponent<SkinnedMeshRenderer>();
                    if (seen && !(skin is null) && skin.Actor is null && skin.enabled && skin.bones != null)   // lưới da liền dựng bằng code: uốn theo xương rồi ghi thẳng toạ độ thế giới
                    {
                        var p = new List<Vector3>();
                        var n = new List<Vector3>();
                        Skinning.Pose(skin, p, n);
                        Mesh(g, skin.sharedMesh, skin, p, n, Mat34.TRS(Vector3.zero, Quaternion.identity, Vector3.one).Rows);
                    }
                    foreach (Transform t in g.transform.Kids) Walk(t.gameObject);
                }

                void Mesh(GameObject g, Mesh m, Renderer r, List<Vector3> pos, List<Vector3> nrm, float[] model)
                {
                    long at = w.BaseStream.Position;
                    int n = m.vertexCount;
                    verts += n;
                    Color own = r.sharedMaterial != null && r.sharedMaterial.shader.name.StartsWith("Universal") ? r.sharedMaterial.color.linear : Color.white;   // khối cơ bản: màu nằm ở vật liệu
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = pos[i], q = i < nrm.Count ? nrm[i] : Vector3.up;
                        Color c = (i < m.Cols.Count ? m.Cols[i] : Color.white) * own;
                        Vector2 u = i < m.Uv0.Count ? m.Uv0[i] : default;
                        Vector4 e = i < m.Uv1.Count ? m.Uv1[i] : default;
                        foreach (float v in new[] { p.x, p.y, p.z, q.x, q.y, q.z, c.r, c.g, c.b, c.a, u.x, u.y, e.x, e.y, e.z, e.w }) w.Write(v);
                    }
                    for (int k = 0; k < m.subMeshCount; k++)
                    {
                        if (m.Subs[k].Count == 0) continue;
                        Material mat = r.sharedMaterials[Math.Min(k, r.sharedMaterials.Length - 1)];
                        if (mat == null) continue;
                        long ia = w.BaseStream.Position;
                        foreach (int t in m.Subs[k]) w.Write(t);
                        tris += m.Subs[k].Count / 3;
                        draws++;
                        string key = Key(mat);
                        if (key == "Fx") Atlas(dir, mat);
                        meshes.Add(new
                        {
                            name = r.shadowCastingMode == ShadowCastingMode.ShadowsOnly ? "Hidden" + g.name : g.name, at, verts = n, cast = r.shadowCastingMode != ShadowCastingMode.Off,
                            subs = new[] { new { mat = key, at = ia, count = m.Subs[k].Count } }, props = Props(mat, key), model,
                        });
                    }
                }
            }
            Light sun = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            Camera cam = Camera.main;
            Color sc = sun.color.linear * sun.intensity, fog = RenderSettings.fogColor.linear, s0 = RenderSettings.ambientSkyColor.linear, s1 = RenderSettings.ambientEquatorColor.linear, s2 = RenderSettings.ambientGroundColor.linear;
            var o = new Dictionary<string, object>
            {
                ["look"] = new
                {
                    toSun = V(-sun.transform.forward), sun = C(sc), shadow = sun.shadowStrength, ambSky = C(s0), ambSide = C(s1), ambGround = C(s2), fog = C(fog),
                    fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance, bloom = 0.6f, globals = Shader.Globals, mats = new Dictionary<string, object>(),
                },
                ["far"] = cam.farClipPlane, ["time"] = Time.time, ["shadowCenter"] = V(shadowCenter), ["shadowRange"] = shadowRange, ["actors"] = actors, ["meshes"] = meshes,
                ["cams"] = new Dictionary<string, object> { ["main"] = new { eye = V(cam.transform.position), look = V(cam.transform.position + cam.transform.forward * 10f), up = V(cam.transform.up), fov = cam.fieldOfView } },
            };
            File.WriteAllText(Path.Combine(dir, name + ".json"), JsonConvert.SerializeObject(o));
            Console.WriteLine(name + " (3D): " + verts + " đỉnh, " + tris + " tam giác, " + draws + " lượt vẽ, " + actors.Count + " nhân vật");
        }

        /// <summary>Nhân vật: model + cả ma trận (xoay, nghiêng, bẹp như HunterView / MonsterView đặt), màu nhân, màu lông.</summary>
        private static object Actor(ActorModel a) => new
        {
            path = a.Path, height = a.Height, model = a.transform.World.Rows, tintLinear = C((a.Skin.sharedMaterial != null ? a.Skin.sharedMaterial.color : Color.white).linear),
            fur = a.Fur.HasValue ? C(a.Fur.Value.linear) : null, ghost = (float[])null, floor = 0f,
            tex = a.Skin.sharedMaterial != null && a.Skin.sharedMaterial.Textures.TryGetValue("_BaseMap", out Texture t) && t != null ? t.name : null,   // mặc áo khác ảnh gốc của model
            props = a.Skin.sharedMaterial != null && a.Skin.sharedMaterial.name == "Molten" ? a.Skin.sharedMaterial.Props : null,
        };

        /// <summary>Bóng mờ (TowerGhosts): cùng model, vẽ cộng sáng.</summary>
        private static object Ghost(GameObject g, Mesh m, MeshRenderer r) => new
        {
            path = m.Actor.Path, height = m.Actor.Height * m.ActorScale, model = g.transform.World.Rows, tintLinear = (float[])null, fur = (float[])null,
            ghost = r.Block.Props[Shader.PropertyToID("_Color")], floor = r.sharedMaterial.Props["_FloorY"][0],
        };

        private static Dictionary<string, float[]> Props(Material m, string key)
        {
            if (key != "Creature") return m.Props;
            Color b = m.Base.linear;
            return new Dictionary<string, float[]>(m.Props) { ["_BaseColor"] = new[] { b.r, b.g, b.b, 1f } };
        }

        private static string Key(Material m)
        {
            float P(string n) => m.Props.TryGetValue(n, out float[] v) ? v[0] : 0f;
            switch (m.shader.name)
            {
                case "PawAI/Arena": return m.Props.ContainsKey("_Cull") && P("_Cull") < 1f ? "ArenaCloth" : "Arena";
                case "PawAI/ArenaFlow": return P("_Mode") < 2f ? "Flow" : P("_Mode") == 2f || P("_Mode") == 5f ? "Door" : P("_Mode") == 4f ? "Runes" : "Halo";
                case "PawAI/Foliage": return "Foliage";
                case "PawAI/Terrain": return "Terrain";
                case "PawAI/Grass": return "Grass";
                case "PawAI/ArenaMotes": return "Motes";
                case "PawAI/GlowAdd": return "Fx";
                case "PawAI/Sky": return m.name == "Cloud" ? "Cloud" : "Sky";
                case "PawAI/Water": return "Water";
                case "PawAI/CreatureSkin": return "Creature";
                case "PawAI/Gen1Eye": return "Eye";
                case "PawAI/Cine": return P("_Floor") > 0.5f ? "CineFloor" : "Cine";
                default: return "Solid";
            }
        }

        private static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] C(Color c) => new[] { c.r, c.g, c.b, 1f };

        private static void Textures(string dir)
        {
            string done = Path.Combine(dir, "tex_Cloud.bin");
            if (File.Exists(done)) return;
            foreach (TexData t in new[] { TextureGen.WaterNoise(), TextureGen.Cloud() })
                Tex(Path.Combine(dir, "tex_" + t.Name + ".bin"), t.Width, t.Height, t.Rgba);
        }

        private static void Tex(string file, int w, int h, byte[] rgba)
        {
            using var b = new BinaryWriter(File.Create(file));
            b.Write(w);
            b.Write(h);
            b.Write(rgba);
        }

        private static void Atlas(string dir, Material m)
        {
            string file = Path.Combine(dir, "tex_GlowAtlas.bin");
            if (File.Exists(file) || !m.Textures.TryGetValue("_MainTex", out Texture t) || !(t is Texture2D x)) return;
            var px = new byte[x.width * x.height * 4];
            for (int i = 0; i < x.Pixels.Length; i++)
            {
                px[i * 4] = x.Pixels[i].r;
                px[i * 4 + 1] = x.Pixels[i].g;
                px[i * 4 + 2] = x.Pixels[i].b;
                px[i * 4 + 3] = x.Pixels[i].a;
            }
            Tex(file, x.width, x.height, px);
        }
    }
}
