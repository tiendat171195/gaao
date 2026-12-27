# -*- coding: utf-8 -*-
"""Đọc FBX của vườn bằng Blender ra đúng định dạng của Tools/GardenShot/fbx.js (khỏi cần gói three + trình duyệt):
    blender -b -P Tools/GardenShot/fbx_blender.py -- <thư mục ra> [phần thứ i/n]
Trục: Unity tay trái (x phải, y lên, z vào trong) = (-x, z, -y) của Blender sau khi nhập FBX theo mặc định."""
import bpy, os, sys, json
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:]
out, part = args[0], (args[1] if len(args) > 1 else "0/1")
here = os.environ.get("REPO") or os.path.abspath(os.path.join(os.path.dirname(__file__), "../.."))
res = os.path.join(here, "Assets/PawAI/Resources")
os.makedirs(out, exist_ok=True)
names = []
for root, _, files in os.walk(os.path.join(res, "Garden")):
    names += [os.path.relpath(os.path.join(root, f), res)[:-4] for f in files if f.endswith(".fbx")]
names += ["Pets/Species/Cat_Baby", "Pets/Species/Cat_Teen"] + ["Battle/Monsters/Mon_" + m for m in ("Slime", "Bat", "Golem", "Mushroom")]
names = sorted(names)
i, n = map(int, part.split("/"))


def conv(a):
    return np.stack([-a[:, 0], a[:, 2], -a[:, 1]], 1)


for name in names[i::n]:
    dst = os.path.join(out, name.replace("/", "__").replace("\\", "__"))
    src = os.path.join(res, name + ".fbx")
    if os.path.exists(dst + ".json") and os.path.getmtime(dst + ".json") > os.path.getmtime(src):
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src, use_anim=False)
    blob, nodes = bytearray(), []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in bpy.data.objects:
        if o.type == "ARMATURE":
            continue
        at = conv(np.array([o.matrix_world.translation[:]]))[0]
        node = {"name": o.name, "at": [float(x) for x in at]}
        if o.type == "MESH":
            me = o.evaluated_get(dg).to_mesh()
            me.calc_loop_triangles()
            nl = len(me.loops)
            co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
            vi = np.empty(nl, int); me.loops.foreach_get("vertex_index", vi)
            nr = np.empty(nl * 3)
            try:
                me.corner_normals.foreach_get("vector", nr)
            except Exception:
                me.calc_normals_split(); me.loops.foreach_get("normal", nr)
            nr = nr.reshape(-1, 3)
            uv = np.zeros(nl * 2)
            if me.uv_layers.active:
                me.uv_layers.active.data.foreach_get("uv", uv)
            uv = uv.reshape(-1, 2)
            M = np.array(o.matrix_world); R = M[:3, :3]; N = np.linalg.inv(R).T
            p = conv(co[vi] @ R.T + M[:3, 3]) - at
            q = conv(nr @ N.T); q /= np.maximum(1e-9, np.linalg.norm(q, axis=1, keepdims=True))
            V = np.concatenate([p, q, uv], 1).astype("<f4")
            U, inv = np.unique(np.round(V, 5), axis=0, return_inverse=True)
            inv = inv.reshape(-1)
            nt = len(me.loop_triangles)
            tl = np.empty(nt * 3, int); me.loop_triangles.foreach_get("loops", tl); tl = tl.reshape(-1, 3)
            tm = np.empty(nt, int); me.loop_triangles.foreach_get("material_index", tm)
            order = np.argsort(tm, kind="stable"); tl, tm = tl[order], tm[order]
            T = inv[tl][:, [0, 2, 1]].astype("<u4")   # lật trục: đổi chiều mặt
            groups = []
            for k in np.unique(tm):
                w = np.where(tm == k)[0]
                groups.append({"start": int(w[0]) * 3, "count": int(len(w)) * 3, "mat": int(k)})
            mats = [(s.material.name if s.material else "Material") for s in o.material_slots] or ["Material"]
            v0 = len(blob); blob += U.astype("<f4").tobytes()
            t0 = len(blob); blob += T.tobytes()
            node["mesh"] = {"verts": len(U), "tris": int(nt), "V": v0, "T": t0, "groups": groups, "mats": mats}
        nodes.append(node)
    open(dst + ".bin", "wb").write(blob)
    json.dump({"nodes": nodes, "unit": 1}, open(dst + ".json", "w"))
    print("OK", name, len(nodes))
