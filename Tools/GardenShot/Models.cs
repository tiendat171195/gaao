using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GardenShot
{
    /// <summary>Resources.Load giả: model FBX đã đọc sẵn bằng fbx.js → cây vật như prefab của Unity, ảnh màu chỉ cần tên (engine.js tự nạp).</summary>
    public static class Models
    {
        private static readonly Dictionary<string, UnityEngine.Object> Cache = new Dictionary<string, UnityEngine.Object>();
        private static string _dir, _res;

        public static void Use(string dir, string res)
        {
            _dir = dir;
            _res = res;
            Resources.Loader = Load;
        }

        private static UnityEngine.Object Load(string path, Type type)
        {
            string key = type.Name + ":" + path;
            if (Cache.TryGetValue(key, out UnityEngine.Object o)) return o;
            o = type == typeof(GameObject) ? Model(path) : type == typeof(Texture2D) ? Image(path) : null;
            return Cache[key] = o;
        }

        private static UnityEngine.Object Image(string path)
        {
            foreach (string ext in new[] { ".jpg", ".png" })
                if (File.Exists(Path.Combine(_res, path + ext)))
                    return new Texture2D(1024, 1024, TextureFormat.RGBA32, true) { name = "file:" + path + ext };
            return null;
        }

        private static GameObject Model(string path)
        {
            string file = Path.Combine(_dir, path.Replace("/", "__")), skip = Environment.GetEnvironmentVariable("NOFBX");   // NOFBX=Tree_|Bush_ : xem thử bản dựng bằng code
            if (!File.Exists(file + ".json") || !string.IsNullOrEmpty(skip) && System.Text.RegularExpressions.Regex.IsMatch(path, skip)) return null;
            JObject d = JObject.Parse(File.ReadAllText(file + ".json"));
            byte[] bin = File.ReadAllBytes(file + ".bin");
            var root = new GameObject(Path.GetFileName(path));
            GameObject.Roots.Remove(root);   // prefab: không nằm trong cảnh
            var mats = new Dictionary<string, Material>();
            var nodes = (JArray)d["nodes"];
            bool single = nodes.Count == 1;   // Unity: file chỉ có 1 lưới thì vật gốc mang luôn lưới đó
            foreach (JObject n in nodes)
            {
                GameObject g = single ? root : new GameObject((string)n["name"]);
                if (!single) g.transform.SetParent(root.transform, false);
                var at = (JArray)n["at"];
                g.transform.localPosition = new Vector3((float)at[0], (float)at[1], (float)at[2]);
                var m = (JObject)n["mesh"];
                if (m == null) continue;
                int verts = (int)m["verts"], tris = (int)m["tris"], v0 = (int)m["V"], t0 = (int)m["T"];
                var pos = new List<Vector3>(verts);
                var nrm = new List<Vector3>(verts);
                var uv = new List<Vector2>(verts);
                for (int i = 0; i < verts; i++)
                {
                    float F(int k) => BitConverter.ToSingle(bin, v0 + (i * 8 + k) * 4);
                    pos.Add(new Vector3(F(0), F(1), F(2)));
                    nrm.Add(new Vector3(F(3), F(4), F(5)));
                    uv.Add(new Vector2(F(6), F(7)));
                }
                var mesh = new Mesh { name = (string)n["name"] };
                mesh.SetVertices(pos);
                mesh.SetNormals(nrm);
                mesh.SetUVs(0, uv);
                var used = new List<Material>();
                int s = 0;
                foreach (JObject q in (JArray)m["groups"])
                {
                    var t = new List<int>();
                    int from = (int)q["start"], count = (int)q["count"];
                    for (int i = from; i < from + count && i < tris * 3; i++) t.Add(BitConverter.ToInt32(bin, t0 + i * 4));
                    mesh.SetTriangles(t, s++);
                    string name = (string)m["mats"][(int)q["mat"]];
                    if (!mats.TryGetValue(name, out Material mat)) mats[name] = mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                    used.Add(mat);
                }
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = used.ToArray();
            }
            return root;
        }
    }
}
