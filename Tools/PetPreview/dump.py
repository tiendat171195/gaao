"""Xuất lưới + xương model thú cho Tools/PetPreview: blender -b --factory-startup -P Tools/PetPreview/dump.py -- <thư mục ra> <tên model> ...
Mỗi model → <tên>.json: đỉnh (tách theo UV) vị trí / pháp tuyến / uv (toạ độ Unity, m), tam giác, trọng số vùng, vị trí xương."""
import json, os, sys
import bpy

out, *names = sys.argv[sys.argv.index("--") + 1:]
os.makedirs(out, exist_ok=True)
u = lambda v: [round(-float(v[0]), 5), round(float(v[2]), 5), round(-float(v[1]), 5)]
for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath="Assets/PawAI/Resources/Pets/Species/" + name + ".fbx")
    ob = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    me = ob.data
    me.calc_loop_triangles()
    me.calc_normals_split()
    mw, nm = ob.matrix_world, ob.matrix_world.to_3x3().inverted().transposed()
    groups = {g.index: g.name for g in ob.vertex_groups}
    zone = []
    for v in me.vertices:
        z = dict(head=0.0, ear0=0.0, ear1=0.0, tail=0.0, leg=0.0, chest=0.0)
        tot = 0.0
        for g in v.groups:
            b = groups[g.group]
            tot += g.weight
            for key, pre in (("head", ("head", "jaw", "ear_")), ("ear0", ("ear_l",)), ("ear1", ("ear_r",)), ("tail", ("tail_",)), ("leg", ("leg_",)), ("chest", ("chest", "neck", "leg_f"))):
                if b.startswith(pre):
                    z[key] += g.weight
        zone.append([round(z[k] / max(tot, 1e-6), 4) for k in ("head", "ear0", "ear1", "tail", "leg", "chest")])
    uv = me.uv_layers[0].data
    seen, V, T = {}, [], []
    for t in me.loop_triangles:
        for l in t.loops:
            vi = me.loops[l].vertex_index
            key = (vi, round(uv[l].uv[0], 5), round(uv[l].uv[1], 5))
            if key not in seen:
                seen[key] = len(V)
                n = (nm @ me.loops[l].normal).normalized()
                V.append(u(mw @ me.vertices[vi].co) + u(n) + [round(uv[l].uv[0], 5), round(uv[l].uv[1], 5)] + zone[vi])
            T.append(seen[key])
    bones = {b.name: u(arm.matrix_world @ b.head_local) for b in arm.data.bones}
    json.dump(dict(name=name, verts=V, tris=T, bones=bones), open(os.path.join(out, name + ".json"), "w"))
    print("DUMP_OK", name, len(V), len(T) // 3)
