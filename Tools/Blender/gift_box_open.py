# -*- coding: utf-8 -*-
"""Hộp quà mở nắp được thật (29/12). Model gen ra là 1 vỏ rỗng, `--split top:Lid:0.72` cắt ngang mặt trên: mở ra thì vành nắp ở lại trên hộp,
trong hộp không có thành, không có đáy, nhìn từ trên thấy xuyên qua (Unity không vẽ mặt sau).
    blender -b -P Tools/Blender/gift_box_open.py -- Assets/PawAI/Resources/Garden/Props/GiftBox.fbx [<ra>.fbx]
Cắt lại ngay dưới vành nắp (cả vành + mặt trên + nơ → Lid), thêm mặt trong của nắp, và cho hộp: gờ, cổ hộp, thành trong, đáy.
Lúc đóng nhìn từ ngoài y như cũ (cùng lưới, cùng ảnh màu). Chạy lại trên file đã sửa thì dừng."""
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
src, dst = args[0], args[-1]
CUT = 0.2715                    # ngay dưới mép dưới của vành nắp (m, trục z Blender)
NECK, NECK_TOP = 0.189, 0.318   # cổ hộp nằm gọn trong nắp lúc đóng
WALL, FLOOR = 0.176, 0.11       # thành trong, đáy (cao hơn ngọn cỏ, không thì cỏ dưới hộp chọc qua đáy)
CAP, CAP_TOP = 0.194, 0.362     # lòng nắp
# ô trống màu trong ảnh GiftBox_Albedo (điểm ảnh, gốc trên trái): xanh sẫm cho mặt trong, vàng nhạt cho đáy (giấy lót)
SHADE, LIGHT, PAPER = (440, 22, 530, 112), (545, 345, 700, 425), (45, 480, 270, 522)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src, use_anim=False)
objs = {o.name: o for o in bpy.data.objects if o.type == 'MESH'}
if set(objs) != {"GiftBox", "Lid"}:
    raise SystemExit("cần đúng 2 lưới GiftBox + Lid, thấy: " + ", ".join(objs))
mat = objs["GiftBox"].data.materials[0]
if min((objs["Lid"].matrix_world @ v.co).z for v in objs["Lid"].data.vertices) < 0.3:
    raise SystemExit("file này đã sửa rồi (vành nắp đã thuộc về Lid)")

bm = bmesh.new()
uvl = bm.loops.layers.uv.new("UVMap")
nl = [bm.loops.layers.float.new("n%d" % k) for k in range(3)]   # pháp tuyến gốc đi theo lưới lúc cắt
for o in (objs["GiftBox"], objs["Lid"]):
    me, M = o.data, o.matrix_world
    me.calc_normals_split()
    R = M.to_3x3().inverted().transposed()
    vs = [bm.verts.new(M @ v.co) for v in me.vertices]
    uv = me.uv_layers.active.data
    for p in me.polygons:
        f = bm.faces.new([vs[i] for i in p.vertices])
        for l, li in zip(f.loops, p.loop_indices):
            l[uvl].uv = uv[li].uv
            n = (R @ me.loops[li].normal).normalized()
            for k in range(3):
                l[nl[k]] = n[k]
bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), dist=1e-6, plane_co=(0, 0, CUT), plane_no=(0, 0, 1))
bmesh.ops.split_edges(bm, edges=[e for e in bm.edges if all(abs(v.co.z - CUT) < 1e-5 for v in e.verts)])
parts = {"GiftBox": [f for f in bm.faces if f.calc_center_median().z < CUT], "Lid": [f for f in bm.faces if f.calc_center_median().z >= CUT]}


def uv_in(box, a, b):
    return ((box[0] + (box[2] - box[0]) * a) / 1024.0, 1.0 - (box[1] + (box[3] - box[1]) * b) / 1024.0)


def inside(name, rings, last, shade, bottom, up):
    """Nối mép cắt vào các vòng 8 cạnh (nửa rộng, cao), khép bằng 1 mặt `last`. up = mặt khép quay lên (đáy hộp) hay xuống (trần nắp)."""
    faces = set(parts[name])
    rim = [e for f in faces for e in f.edges if e.is_boundary and all(abs(v.co.z - CUT) < 1e-4 for v in e.verts)]
    rim = list(dict.fromkeys(rim))
    ch = 0.012   # vát góc cho khớp góc bo của hộp
    loops = []
    for r, z in rings:
        c = r - ch
        loops.append([bm.verts.new((x, y, z)) for x, y in ((r, -c), (r, c), (c, r), (-c, r), (-r, c), (-r, -c), (-c, -r), (c, -r))])
    first = [bm.edges.new((loops[0][i], loops[0][(i + 1) % 8])) for i in range(8)]
    made = [g for g in bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=rim + first, normal=(0, 0, 1 if up else -1))["geom"] if isinstance(g, bmesh.types.BMFace)]
    made = [f for f in made if max(max(abs(v.co.x), abs(v.co.y)) for v in f.verts) > rings[0][0] + 1e-4 or bm.faces.remove(f)]   # bỏ phần lấp giữa lòng
    for a, b in zip(loops, loops[1:]):
        for i in range(8):
            j = (i + 1) % 8
            made.append(bm.faces.new((a[i], a[j], b[j], b[i])))
    end = bm.faces.new(loops[-1])
    lo, hi = min(z for _, z in rings), max(z for _, z in rings)
    for f in made + [end]:
        f.normal_update()
        c, n = f.calc_center_median(), f.normal
        if abs(n.z) > 0.7:
            want = Vector((0, 0, 1 if up else -1))
        else:   # thành đứng: cổ hộp quay ra ngoài, lòng hộp / lòng nắp quay vào trong
            out = Vector((c.x, c.y, 0)).normalized()
            want = out if up and Vector((c.x, c.y)).length > 0.5 * (NECK + WALL) * 0.98 and abs(n.dot(out)) > 0.5 and max(abs(c.x), abs(c.y)) > 0.5 * (NECK + WALL) else -out
        if n.dot(want) < 0:
            f.normal_flip()
            f.normal_update()
        flat = f is end
        for l in f.loops:
            co = l.vert.co
            if flat or abs(f.normal.z) > 0.7:
                l[uvl].uv = uv_in(last if flat else shade, 0.5 + co.x * 2.2, 0.5 + co.y * 2.2)
            else:
                side = co.y if abs(f.normal.x) > abs(f.normal.y) else co.x
                l[uvl].uv = uv_in(shade, 0.5 + side * 2.2, 0.05 + 0.9 * (hi - co.z) / (hi - lo))
            for k in range(3):
                l[nl[k]] = f.normal[k]
    parts[name] += made + [end]


inside("GiftBox", [(NECK, CUT), (NECK, NECK_TOP), (WALL, NECK_TOP), (WALL, FLOOR)], PAPER, SHADE, FLOOR, True)
inside("Lid", [(CAP, CUT), (CAP, CAP_TOP)], SHADE, SHADE, CAP_TOP, False)

for o in list(objs.values()):
    bpy.data.objects.remove(o, do_unlink=True)
out = []
for name, faces in parts.items():
    pts = np.array([v.co[:] for f in faces for v in f.verts])
    at = (pts.min(0) + pts.max(0)) * 0.5
    ids, co, poly = {}, [], []
    for f in faces:
        for v in f.verts:
            if v not in ids:
                ids[v] = len(co)
                co.append(np.array(v.co[:]) - at)
        poly.append([ids[v] for v in f.verts])
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(c) for c in co], [], poly)
    uvs = me.uv_layers.new(name="UVMap")
    ns = []
    for f, p in zip(faces, me.polygons):
        p.use_smooth = True
        for l, li in zip(f.loops, p.loop_indices):
            uvs.data[li].uv = l[uvl].uv
            ns.append(Vector([l[k] for k in nl]).normalized())
    me.use_auto_smooth = True
    me.normals_split_custom_set([tuple(n) for n in ns])
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    ob.location = at
    bpy.context.scene.collection.objects.link(ob)
    out.append(ob)
    print("%s: %d tam giác, z %.3f..%.3f" % (name, sum(len(p) - 2 for p in poly), pts[:, 2].min(), pts[:, 2].max()))

bpy.ops.object.select_all(action='DESELECT')
for o in out:
    o.select_set(True)
bpy.context.view_layer.objects.active = out[0]
bpy.ops.export_scene.fbx(filepath=os.path.abspath(dst), use_selection=True, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True,
                         mesh_smooth_type='FACE', colors_type='LINEAR', apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', apply_unit_scale=True, bake_space_transform=False,
                         add_leaf_bones=False, bake_anim=False, use_custom_props=False, path_mode='STRIP', embed_textures=False)
