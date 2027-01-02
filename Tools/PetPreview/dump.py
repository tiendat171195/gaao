"""Xuất lưới + xương model thú cho Tools/PetPreview: blender -b --factory-startup -P Tools/PetPreview/dump.py -- <thư mục ra> <tên model> ...
Mỗi model → <tên>.json: đỉnh (tách theo UV) vị trí / pháp tuyến / uv (toạ độ Unity, m), tam giác, trọng số vùng, vị trí + cha của xương,
trọng số da (4 xương mỗi đỉnh, như Unity: "skin" = [xương × 4, trọng số × 4])."""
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
    order = [b.name for b in arm.data.bones]   # cha luôn đứng trước con
    index = {n: i for i, n in enumerate(order)}
    zone, skin = [], []
    for v in me.vertices:
        top = sorted(((g.weight, index[groups[g.group]]) for g in v.groups if groups[g.group] in index and g.weight > 1e-4), reverse=True)[:4]
        k = sum(w for w, _ in top) or 1.0
        top = [(w / k, b) for w, b in top] + [(0.0, 0)] * (4 - len(top))
        skin.append([b for _, b in top] + [round(w, 4) for w, _ in top])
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
    seen, V, T, K = {}, [], [], []
    for t in me.loop_triangles:
        for l in t.loops:
            vi = me.loops[l].vertex_index
            key = (vi, round(uv[l].uv[0], 5), round(uv[l].uv[1], 5), *(round(c, 2) for c in me.loops[l].normal))   # như Unity: khác pháp tuyến là đỉnh khác
            if key not in seen:
                seen[key] = len(V)
                n = (nm @ me.loops[l].normal).normalized()
                V.append(u(mw @ me.vertices[vi].co) + u(n) + [round(uv[l].uv[0], 5), round(uv[l].uv[1], 5)] + zone[vi])
                K.append(skin[vi])
            T.append(seen[key])
    bones = {b.name: u(arm.matrix_world @ b.head_local) for b in arm.data.bones}
    parents = {b.name: b.parent.name if b.parent else None for b in arm.data.bones}
    json.dump(dict(name=name, verts=V, tris=T, bones=bones, order=order, parents=parents, skin=K), open(os.path.join(out, name + ".json"), "w"))
    print("DUMP_OK", name, len(V), len(T) // 3)
