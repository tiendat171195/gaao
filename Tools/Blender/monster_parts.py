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


def close_holes(ob):
    """Lưới Hunyuan hay có vài mảnh tam giác lẻ cắm lệch (cạnh dính 1 hoặc 3–4 mặt), thường giấu trong nách: khi tay xoay chúng lòi ra thành mảng đen.
    Xóa mảnh lẻ (mặt có từ 2 cạnh không đúng 2 mặt), rồi vá lỗ khép kín còn lại."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    gone = 0
    for _ in range(4):
        bad = [f for f in bm.faces if sum(1 for e in f.edges if len(e.link_faces) != 2) >= 2]
        if not bad:
            break
        gone += len(bad)
        bmesh.ops.delete(bm, geom=bad, context='FACES_ONLY')
        loose = [v for v in bm.verts if not v.link_faces]
        if loose:
            bmesh.ops.delete(bm, geom=loose, context='VERTS')
    b = [e for e in bm.edges if len(e.link_faces) == 1]
    filled = len(bmesh.ops.holes_fill(bm, edges=b, sides=0)["faces"]) if b else 0
    left = sum(1 for e in bm.edges if len(e.link_faces) != 2)
    bm.to_mesh(ob.data)
    ob.data.update()
    bm.free()
    print("HOLES: xóa %d mảnh lẻ, vá %d mặt, còn %d cạnh không kín" % (gone, filled, left))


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
    Dưới vai (z < `below`): chia mặt cho tay hay thân bằng loang theo bề mặt từ chỗ chắc chắn (giữa thân, ngoài cánh tay), tách cạnh giữa 2 bên,
    vá kín miệng hở mỗi bên (quạt tam giác quanh 1 đỉnh giữa) để giơ tay không lộ lỗ, rồi gán dứt khoát: tay 1, thân 0. Vai giữ trọng số mượt."""
    import bmesh
    import heapq
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    W = {name: w for name, (w, _, _) in parts.items()}
    P = verts(ob)
    half = np.abs(P[:, 0]).max()
    # 1) chủ của mặt: trên vai theo trọng số mượt; dưới vai chỉ gieo chỗ chắc chắn rồi loang (Dijkstra theo khoảng cách tâm mặt)
    own, dist, heap = {}, {}, []
    for f in bm.faces:
        c = f.calc_center_median()
        means = {name: float(np.mean([w[v.index] for v in f.verts])) for name, w in W.items()}
        best = max(means, key=means.get)
        seed = None
        if c.z >= below:
            seed = best if means[best] > 0.5 else "body"
        elif means[best] > 0.95:
            seed = best
        elif max(means.values()) < 0.02 and abs(c.x) < 0.30 * half:
            seed = "body"
        if seed is not None:
            own[f.index] = seed
            dist[f.index] = 0.0
            heapq.heappush(heap, (0.0, f.index))
    while heap:
        d, fi = heapq.heappop(heap)
        if d > dist.get(fi, 1e18):
            continue
        f = bm.faces[fi]
        c = f.calc_center_median()
        for e in f.edges:
            for g in e.link_faces:
                if g.index == fi or g.calc_center_median().z >= below and g.index in own and dist[g.index] == 0.0:
                    continue
                nd = d + (g.calc_center_median() - c).length
                if nd < dist.get(g.index, 1e18):
                    dist[g.index] = nd
                    own[g.index] = own[fi]
                    heapq.heappush(heap, (nd, g.index))
    face_owner = {f: (own.get(f.index) if own.get(f.index) != "body" else None) for f in bm.faces}
    # 2) mảnh lẻ của tay không nối khối tay chính: trả về thân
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
        print("DETACH %s: khối %d mặt, %d mảnh lẻ về thân" % (name, len(comps[0]) if comps else 0, len(comps) - 1))
    # 3) tách cạnh giữa tay và thân dưới vai
    cut = [e for e in bm.edges if len(e.link_faces) == 2 and face_owner[e.link_faces[0]] != face_owner[e.link_faces[1]]
           and max(v.co.z for v in e.verts) < below]
    n_before = len(bm.verts)
    bmesh.ops.split_edges(bm, edges=cut)
    # 4) vá miệng hở: mỗi khe (cạnh biên phía tay + phía thân, nối nhau ở 2 đầu khe) thành quạt tam giác quanh MỘT đỉnh giữa dùng chung,
    #    đỉnh giữa nặng nửa tay nửa thân: giơ tay thì miệng vá căng như mái lều nhưng luôn kín (không lộ lòng trong đen)
    uv = bm.loops.layers.uv.active
    left = {e for e in bm.edges if len(e.link_faces) == 1 and max(v.co.z for v in e.verts) < below + 1e-4}
    fan_faces, centers = [], {}
    while left:
        e0 = left.pop()
        chain, stack = [e0], [e0]
        while stack:
            e = stack.pop()
            for v in e.verts:
                for g in v.link_edges:
                    if g in left:
                        left.discard(g)
                        chain.append(g)
                        stack.append(g)
        vs = {v for e in chain for v in e.verts}
        if all(len({face_owner.get(f) for f in v.link_faces}) > 1 for v in vs):
            continue   # khe chưa hở (mọi đỉnh vẫn dùng chung 2 bên): không có miệng để vá
        cv = bm.verts.new(sum((v.co for v in vs), Vector()) / len(vs))
        for e in chain:
            f = e.link_faces[0]
            a, b = e.verts
            for lp in f.loops:   # mặt kề đi a→b thì quạt đi b→a
                if lp.vert == a and lp.link_loop_next.vert == b:
                    a, b = b, a
                    break
            try:
                nf = bm.faces.new((a, b, cv))
            except ValueError:
                continue
            nf.material_index = f.material_index
            nf.smooth = f.smooth
            if uv is not None:   # màu miệng vá lấy theo mặt kề để khỏi thành mảng lạ
                luv = {lp.vert: lp[uv].uv.copy() for lp in f.loops}
                m = sum(luv.values(), Vector((0.0, 0.0))) / len(luv)
                for lp in nf.loops:
                    lp[uv].uv = luv.get(lp.vert, m)
            fan_faces.append(nf)
            face_owner[nf] = face_owner.get(f)
        centers[cv] = list(vs)
    bm.verts.index_update()
    bm.verts.ensure_lookup_table()
    bm.to_mesh(ob.data)
    ob.data.update()
    # 5) trọng số mới: dưới vai theo chủ của mặt dính đỉnh, trên vai giữ công thức mượt
    P = verts(ob)
    owner_v = [set() for _ in range(len(P))]
    for f in bm.faces:
        o = face_owner.get(f)
        for v in f.verts:
            owner_v[v.index].add(o)
    out = {}
    for name, (w, head, tail) in parts.items():
        nw = np.zeros(len(P))
        k = min(n_before, len(w))
        nw[:k] = w[:k]
        for i in range(len(P)):
            if P[i, 2] < below:
                nw[i] = 1.0 if owner_v[i] == {name} else (0.0 if name not in owner_v[i] else nw[i])
        for cv, members in centers.items():   # đỉnh giữa miệng vá: trung bình 2 mép (≈ nửa tay nửa thân)
            nw[cv.index] = float(np.mean([nw[v.index] for v in members]))
        out[name] = (nw, head, tail)
    bm.free()
    print("DETACH: tách %d cạnh, vá %d miệng (%d tam giác), %d đỉnh mới" % (len(cut), len(centers), len(fan_faces), len(P) - n_before))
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
    close_holes(ob)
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
