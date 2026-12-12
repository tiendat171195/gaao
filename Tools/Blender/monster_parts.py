# -*- coding: utf-8 -*-
"""
monster_parts.py — Tách phần cử động cho model quái (Phase 1, Hunyuan 3D) để MonsterView cho cánh / tay / mũ chạy theo hoạt cảnh có sẵn.

Nhận FBX quái đã khớp cỡ (garden_slots.py fit, mặt trước +Z Unity), thêm xương Root + xương phần, trọng số da mượt quanh khớp, xuất FBX:
    blender -b --factory-startup -P Tools/Blender/monster_parts.py -- Mon_Bat.fbx Assets/PawAI/Resources/Battle/Monsters/Mon_Bat.fbx bat [out/mon_bat]

Kiểu (tham số thứ 3):
  bat      : Wing0 (trái), Wing1 (phải) — khớp ở gốc cánh sát thân
  golem    : Arm0 (trái), Arm1 (phải) — khớp ở vai, cánh nhỏ sau lưng không theo tay
  mushroom : Cap — khớp ở chân mũ (chỗ mũ phình ra khỏi thân)
Tên xương là tên MonsterView tìm (PropModels.FindPart). Trái = phía -X Unity của model nhìn từ trước (= +X Blender).
Tham số 4 (tùy chọn): tiền tố ảnh xem trước: _rest.png, _pose.png (phần cử động xoay thử) và _w.png (màu = trọng số phần).
"""

import bpy
import math
import sys
import numpy as np
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def smooth(x, a, b):
    t = np.clip((x - a) / max(b - a, 1e-6), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def load(path):
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in list(bpy.data.objects):
        if o.type not in ('MESH',):
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in ob.users_collection:
        pass
    if ob.parent:
        mw = ob.matrix_world.copy()
        ob.parent = None
        ob.matrix_world = mw
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return ob


def verts(ob):
    n = len(ob.data.vertices)
    co = np.empty(n * 3)
    ob.data.vertices.foreach_get("co", co)
    return co.reshape(n, 3)


def parts_bat(P):
    """Cánh: phần xa thân theo bề ngang (X Blender), không lấy tai (cao trên đầu)."""
    H = P[:, 2].max() - P[:, 2].min()
    z0 = P[:, 2].min()
    half = np.abs(P[:, 0]).max()
    a, b = 0.34 * half, 0.48 * half
    zr = (P[:, 2] - z0) / H
    ear = smooth(zr, 0.80, 0.86)   # tai nhọn trên đầu
    out = {}
    for name, side in (("Wing0", 1.0), ("Wing1", -1.0)):
        w = smooth(side * P[:, 0], a, b) * (1.0 - ear)
        band = (side * P[:, 0] > a) & (side * P[:, 0] < b) & (zr < 0.8)
        root = Vector((side * a, float(P[band, 1].mean()), float(P[band, 2].mean())))
        tip = Vector((side * half, root.y, root.z))
        out[name] = (w, root, tip)
    return out


def parts_golem(P):
    """Tay: 2 bên thân, dưới vai; cánh sau lưng (cao + phía sau) không theo tay."""
    z0 = P[:, 2].min()
    H = P[:, 2].max() - z0
    zr = (P[:, 2] - z0) / H
    half = np.abs(P[:, 0]).max()
    ymin, ymax = P[:, 1].min(), P[:, 1].max()
    yr = (P[:, 1] - ymin) / max(ymax - ymin, 1e-6)   # 0 = trước mặt (-Y Blender), 1 = sau lưng
    # thân: bề ngang ở tầm hông (giữa, dưới tay) — tay buông xa thân
    a, b = 0.50 * half, 0.62 * half
    shoulder = 0.80
    wing = smooth(yr, 0.62, 0.72) * smooth(zr, 0.62, 0.70)   # cánh nhỏ sau lưng
    out = {}
    for name, side in (("Arm0", 1.0), ("Arm1", -1.0)):
        w = smooth(side * P[:, 0], a, b) * (1.0 - smooth(zr, shoulder, shoulder + 0.06)) * (1.0 - wing)
        sel = (side * P[:, 0] > b) & (zr < shoulder) & (zr > shoulder - 0.15)
        root = Vector((side * a, float(P[sel, 1].mean()) if sel.any() else 0.0, z0 + shoulder * H))
        tip = Vector((root.x + side * 0.1 * half, root.y, z0 + 0.25 * H))
        out[name] = (w, root, tip)
    return out


def parts_mushroom(P):
    """Mũ: từ chỗ mũ phình ra trở lên. Đo bề sâu trước-sau (Y Blender) để cánh nhỏ 2 bên không làm lệch: dò xuống từ chỗ sâu nhất nửa trên tới khi bề sâu tụt dưới 80 %."""
    z0 = P[:, 2].min()
    H = P[:, 2].max() - z0
    zr = (P[:, 2] - z0) / H
    r = np.abs(P[:, 1])
    bins = np.linspace(0.0, 1.0, 41)
    rad = np.array([r[(zr >= bins[i]) & (zr < bins[i + 1])].max() if ((zr >= bins[i]) & (zr < bins[i + 1])).any() else 0.0
                    for i in range(40)])
    top = int(np.argmax(rad[20:])) + 20   # chỗ rộng nhất ở nửa trên = vành mũ
    i = top
    while i > 0 and rad[i] > 0.80 * rad[top]:
        i -= 1
    zc = bins[i + 1]
    w = smooth(zr, zc - 0.01, zc + 0.05)
    root = Vector((0.0, 0.0, z0 + zc * H))
    tip = Vector((0.0, 0.0, z0 + H))
    return {"Cap": (w, root, tip)}


KINDS = {"bat": parts_bat, "golem": parts_golem, "mushroom": parts_mushroom}


def detach(ob, parts, below):
    """Tay buông sát hông thường dính liền thân ở bàn tay / cẳng tay: xoay tay sẽ kéo giãn mặt nối thành vệt dài.
    Tách cạnh giữa mặt thuộc tay và mặt thuộc thân ở dưới vai (z < `below`), rồi gán dứt khoát dưới vai: tay 1, thân 0. Vai giữ trọng số mượt."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    W = {name: w for name, (w, _, _) in parts.items()}
    own = {}
    for f in bm.faces:
        best, bw = None, 0.5
        for name, w in W.items():
            m = float(np.mean([w[v.index] for v in f.verts]))
            if m > bw:
                best, bw = name, m
        own[f.index] = best
    cut = [e for e in bm.edges if len(e.link_faces) == 2 and own[e.link_faces[0].index] != own[e.link_faces[1].index]
           and max(v.co.z for v in e.verts) < below]
    n_before = len(bm.verts)
    face_owner = {f: own[f.index] for f in bm.faces}
    bmesh.ops.split_edges(bm, edges=cut)
    bm.verts.index_update()
    bm.verts.ensure_lookup_table()
    bm.to_mesh(ob.data)
    ob.data.update()
    # mảnh lẻ (vảy đá ở hông lọt vào vùng ngang của tay) không nối với khối tay chính: trả về thân, khỏi bay theo tay
    for name in W:
        fs = [f for f in bm.faces if face_owner.get(f) == name]
        seen, comps = set(), []
        for f0 in fs:
            if f0 in seen:
                continue
            comp, stack = [], [f0]
            seen.add(f0)
            while stack:
                f = stack.pop()
                comp.append(f)
                for e in f.edges:
                    for g in e.link_faces:
                        if g not in seen and face_owner.get(g) == name:
                            seen.add(g)
                            stack.append(g)
            comps.append(comp)
        comps.sort(key=len, reverse=True)
        for comp in comps[1:]:
            for f in comp:
                face_owner[f] = None
        print("DETACH %s: giữ khối %d mặt, trả %d mảnh lẻ về thân" % (name, len(comps[0]) if comps else 0, len(comps) - 1))
    # trọng số mới: dưới vai theo chủ của mặt dính đỉnh, trên vai giữ công thức mượt (đỉnh cũ giữ chỉ số, đỉnh mới tách ra lấy giá trị đỉnh gốc theo vị trí)
    P = verts(ob)
    owner_v = [set() for _ in range(len(P))]
    for f in bm.faces:
        o = face_owner.get(f)
        for v in f.verts:
            owner_v[v.index].add(o)
    out = {}
    for name, (w, head, tail) in parts.items():
        nw = np.zeros(len(P))
        nw[:min(n_before, len(w))] = w[:min(n_before, len(P))]
        for i in range(len(P)):
            if P[i, 2] < below:
                nw[i] = 1.0 if owner_v[i] == {name} else (0.0 if name not in owner_v[i] else nw[i])
        out[name] = (nw, head, tail)
    bm.free()
    print("DETACH: tách %d cạnh, thêm %d đỉnh" % (len(cut), len(P) - n_before))
    return out


def build(ob, parts):
    P = verts(ob)
    arm_data = bpy.data.armatures.new("Rig")
    rig = bpy.data.objects.new("Rig", arm_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    root = arm_data.edit_bones.new("Root")
    zmin = float(P[:, 2].min())
    root.head = Vector((0.0, 0.0, zmin))
    root.tail = Vector((0.0, 0.0, zmin + 0.3 * (P[:, 2].max() - zmin)))
    for name, (w, head, tail) in parts.items():
        eb = arm_data.edit_bones.new(name)
        eb.head = head
        eb.tail = tail if (tail - head).length > 1e-3 else head + Vector((0, 0, 0.1))
        eb.parent = root
    bpy.ops.object.mode_set(mode='OBJECT')
    total = np.zeros(len(P))
    for name, (w, _, _) in parts.items():
        total += w
    scale = np.where(total > 1.0, 1.0 / np.maximum(total, 1e-6), 1.0)
    groups = {"Root": ob.vertex_groups.new(name="Root")}
    for name in parts:
        groups[name] = ob.vertex_groups.new(name=name)
    rest = 1.0 - np.minimum(total, 1.0)
    for i in range(len(P)):
        if rest[i] > 1e-4:
            groups["Root"].add([i], float(rest[i]), 'REPLACE')
        for name, (w, _, _) in parts.items():
            v = float(w[i] * scale[i])
            if v > 1e-4:
                groups[name].add([i], v, 'REPLACE')
    md = ob.modifiers.new("Armature", 'ARMATURE')
    md.object = rig
    ob.parent = rig
    for name, (w, _, _) in parts.items():
        print("PART %s: %d đỉnh theo phần (>0.5), khớp (%.3f, %.3f, %.3f)" % (name, int((w > 0.5).sum()), *parts[name][1]))
    return rig


def export(rig, ob, path):
    bpy.ops.object.select_all(action='DESELECT')
    rig.select_set(True)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'}, use_mesh_modifiers=False,
                             add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', apply_unit_scale=True, use_armature_deform_only=False,
                             path_mode='COPY', embed_textures=True, primary_bone_axis='Y', secondary_bone_axis='X')


def pose_test(rig, kind):
    pb = rig.pose.bones
    for b in pb:
        b.rotation_mode = 'XYZ'
    if kind == "bat":   # vỗ cánh: xoay quanh trục trước-sau (Y Blender)
        pb["Wing0"].rotation_euler = (0, 0, 0)
        pb["Wing0"].matrix_basis = pb["Wing0"].matrix_basis
    return pb


def set_world_rot(rig, name, axis, deg):
    """Xoay xương `name` quanh trục thế giới `axis` (trục Blender) qua khớp của nó."""
    from mathutils import Matrix
    pb = rig.pose.bones[name]
    bone = pb.bone
    rest = bone.matrix_local.to_3x3()
    ax_local = (rest.inverted() @ Vector(axis)).normalized()
    pb.rotation_mode = 'QUATERNION'
    from mathutils import Quaternion
    pb.rotation_quaternion = Quaternion(ax_local, math.radians(deg))


def render(ob, rig, prefix, kind, parts):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples = 24
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = 512
    w = bpy.data.worlds.new('w')
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.9, 0.92, 0.95, 1)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy = 3
    sun.rotation_euler = (0.7, 0.2, 0.8)
    sc.collection.objects.link(sun)
    mn = Vector((1e9,) * 3)
    mx = Vector((-1e9,) * 3)
    for c in ob.bound_box:
        p = ob.matrix_world @ Vector(c)
        mn = Vector(map(min, mn, p))
        mx = Vector(map(max, mx, p))
    ctr = (mn + mx) / 2
    size = max(mx - mn) * 1.5
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = size * 1.2
    d = Vector((0.9, -1, 0.45)).normalized()
    cam.location = ctr + d * size * 3
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = prefix + "_rest.png"
    bpy.ops.render.render(write_still=True)
    if kind == "bat":
        set_world_rot(rig, "Wing0", (0, 1, 0), -45)
        set_world_rot(rig, "Wing1", (0, 1, 0), 45)
    elif kind == "golem":
        set_world_rot(rig, "Arm0", (0, 1, 0), 100)
        set_world_rot(rig, "Arm1", (0, 1, 0), -100)
    else:
        set_world_rot(rig, "Cap", (1, 0, 0), 15)
    bpy.context.view_layer.update()
    sc.render.filepath = prefix + "_pose.png"
    bpy.ops.render.render(write_still=True)
    for b in rig.pose.bones:
        b.rotation_quaternion = (1, 0, 0, 0)
    # trọng số: tô màu đỏ = theo phần
    P = verts(ob)
    tot = np.zeros(len(P))
    for name, (wt, _, _) in parts.items():
        tot += wt
    tot = np.clip(tot, 0, 1)
    me = ob.data
    col = me.color_attributes.new("W", 'FLOAT_COLOR', 'POINT')
    for i, v in enumerate(tot):
        col.data[i].color = (0.15 + 0.85 * v, 0.2 * (1 - v) + 0.1, 0.9 * (1 - v) + 0.05, 1)
    m = bpy.data.materials.new("wm")
    m.use_nodes = True
    nt = m.node_tree
    a = nt.nodes.new("ShaderNodeAttribute")
    a.attribute_name = "W"
    nt.links.new(a.outputs[0], nt.nodes["Principled BSDF"].inputs[0])
    keep = [s.material for s in ob.material_slots]
    for s in ob.material_slots:
        s.material = m
    cam.location = ctr + Vector((0, -1, 0.1)).normalized() * size * 3
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = prefix + "_w.png"
    bpy.ops.render.render(write_still=True)
    for s, k in zip(ob.material_slots, keep):
        s.material = k
    me.color_attributes.remove(me.color_attributes["W"])


def main():
    src, out, kind = ARGS[0], ARGS[1], ARGS[2]
    prefix = ARGS[3] if len(ARGS) > 3 else None
    ob = load(src)
    parts = KINDS[kind](verts(ob))
    if kind == "golem":
        P = verts(ob)
        z0 = P[:, 2].min()
        parts = detach(ob, parts, z0 + 0.70 * (P[:, 2].max() - z0))
    rig = build(ob, parts)
    export(rig, ob, out)
    print("PARTS_OK", out)
    if prefix:
        render(ob, rig, prefix, kind, parts)


main()
