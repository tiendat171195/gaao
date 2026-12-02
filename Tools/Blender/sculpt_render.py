# -*- coding: utf-8 -*-
"""
sculpt_render.py — Dựng ảnh xem trước thân thú da liền Phase 20 (lưới PLY màu đỉnh + JSON mắt do Tools/SpeciesPreview --sculpt xuất ra).
Ảnh này dùng ĐÚNG lưới game dựng lúc chạy (cùng code C#), chỉ khác shader.

    dotnet run --project Tools/SpeciesPreview -c Release -- --sculpt <thư mục> [all|test|cat|tiger|sparrow|snake|dragon]
    blender -b -P Tools/Blender/sculpt_render.py -- <thư mục> <tên1,tên2,...|all> <thư mục ảnh> [cỡ ảnh] [mẫu Cycles]
    python3 Tools/Blender/sculpt_sheet.py <thư mục lưới> <thư mục ảnh> <ảnh bảng.jpg> <tiêu đề> [cột]

Toạ độ: game Unity (x phải, y lên, z trước) -> Blender (x, y, z) = (-x, -z, y) như bộ FBX Phase 19.
"""

import bpy
import bmesh
import json
import math
import os
import sys
from mathutils import Vector, Matrix


def u2b(v):
    return Vector((-v[0], -v[2], v[1]))


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def skin_material():
    m = bpy.data.materials.new("skin")
    m.use_nodes = True
    nt = m.node_tree
    nodes, links = nt.nodes, nt.links
    bsdf = nodes["Principled BSDF"]
    col = nodes.new("ShaderNodeVertexColor")
    col.layer_name = "Col"
    uv = nodes.new("ShaderNodeUVMap")
    sep = nodes.new("ShaderNodeSeparateXYZ")
    links.new(uv.outputs["UV"], sep.inputs[0])
    links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
    # bóng: roughness = 0.85 - 0.6 * gloss ; ánh kim = metal
    mr = nodes.new("ShaderNodeMath")
    mr.operation = 'MULTIPLY_ADD'
    mr.inputs[1].default_value = -0.6
    mr.inputs[2].default_value = 0.85
    links.new(sep.outputs["X"], mr.inputs[0])
    links.new(mr.outputs[0], bsdf.inputs["Roughness"])
    links.new(sep.outputs["Y"], bsdf.inputs["Metallic"])
    # phát sáng = màu * alpha
    links.new(col.outputs["Color"], bsdf.inputs["Emission Color"])
    em = nodes.new("ShaderNodeMath")
    em.operation = 'MULTIPLY'
    em.inputs[1].default_value = 1.6
    links.new(col.outputs["Alpha"], em.inputs[0])
    links.new(em.outputs[0], bsdf.inputs["Emission Strength"])
    # lông tơ: chút sheen
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = 0.35
    if "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = 0.08
    return m


def eye_image(name, iris, pupil, glow, side, size=160):
    """Giống shader mắt trong game (Gen1Eye): mống mắt to sáng giữa -> tối ra viền, vân tỏa, đồng tử, 2 đốm sáng; ngoài mống mắt gần như đen."""
    img = bpy.data.images.new(name, size, size)
    px = [0.0] * (size * size * 4)

    def sstep(a, b, x):
        t = min(1.0, max(0.0, (x - a) / (b - a)))
        return t * t * (3 - 2 * t)

    for j in range(size):
        v = (j + 0.5) / size * 2 - 1
        for i in range(size):
            u = (i + 0.5) / size * 2 - 1
            dx, dy = u + 0.07 * side, v + 0.04
            rn = math.sqrt(dx * dx + dy * dy) / 0.64
            k = 2.2 + (1.45 - 2.2) * sstep(0.0, 0.42, rn)
            k = k + (1.0 - k) * sstep(0.42, 0.78, rn)
            k = k + (0.28 - k) * sstep(0.78, 0.93, rn)
            k = k + (0.035 - k) * sstep(0.93, 1.0, rn)
            ang = math.atan2(dy, dx)
            streak = 0.88 + 0.16 * math.sin(ang * 14.0 + math.sin(ang * 5.0) * 2.0) * sstep(0.15, 0.55, rn)
            c = [iris[0] * k * streak * 0.55, iris[1] * k * streak * 0.55, iris[2] * k * streak * 0.55]
            pr = math.sqrt((dx / max(0.01, pupil[0])) ** 2 + (dy / max(0.01, pupil[1])) ** 2)
            t = sstep(0.86, 1.0, pr)
            c = [0.006 + (x - 0.006) * t for x in c]
            h1 = 1.0 - sstep(0.11, 0.15, math.hypot(u + 0.30, v - 0.34))
            h2 = 1.0 - sstep(0.05, 0.075, math.hypot(u - 0.24, v + 0.22))
            hl = min(1.0, h1 + h2 * 0.75)
            c = [min(1.0, x + hl) for x in c]
            o = (j * size + i) * 4
            px[o:o + 4] = [c[0], c[1], c[2], 1.0]
    img.pixels = px
    return img


def add_eye(e, parent_name):
    c = u2b(e["center"])
    f = u2b(e["forward"]).normalized()
    up = u2b(e["up"]).normalized()
    rgt = f.cross(up).normalized()
    up = rgt.cross(f).normalized()
    r = e["radius"]
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=r, location=(0, 0, 0))
    o = bpy.context.active_object
    o.name = "eye_" + parent_name
    me = o.data
    # UV = toạ độ mắt nhìn thẳng (x phải, y lên) / bán kính — giống shader mắt trong game
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            # trục cục bộ sphere: z = hướng nhìn
            uvl.data[li].uv = (-v.x / r * 0.5 + 0.5, v.y / r * 0.5 + 0.5)
    bpy.ops.object.shade_smooth()
    # xoay: z cục bộ -> f, y cục bộ -> up
    m = Matrix((rgt, up, f)).transposed()
    k_open = max(0.14, min(1.0, e.get("open", 1.0)))   # Phase 20.4: mắt nhắm / chớp = dẹt theo trục lên của mắt
    o.matrix_world = Matrix.Translation(c) @ m.to_4x4() @ Matrix.Diagonal((1.0, k_open, 1.0, 1.0))
    mat = bpy.data.materials.new("eye")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = eye_image("eyeimg_" + o.name + str(e["side"]), e["iris"], e["pupil"], e.get("glow", 0), e["side"])
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.08
    if "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = 0.6
    if e.get("glow", 0) > 0:
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 1.2 * e["glow"]
    o.data.materials.append(mat)
    return o


def import_creature(folder, name, offset, mat):
    path = os.path.join(folder, name + ".ply")
    bpy.ops.wm.ply_import(filepath=path)
    o = bpy.context.active_object
    o.name = name
    me = o.data
    # Unity -> Blender: (x, y, z) -> (-x, -z, y)
    conv = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
    me.transform(conv)
    me.flip_normals()   # phép đổi trục là phản chiếu: lật lại để mặt ngoài hướng ra
    for p in me.polygons:
        p.use_smooth = True
    o.data.materials.append(mat)
    info = json.load(open(os.path.join(folder, name + ".json"), encoding="utf-8"))
    eyes = [add_eye(e, name) for e in info["eyes"]]
    k = info.get("scale", 1.0)
    root = bpy.data.objects.new("root_" + name, None)
    bpy.context.scene.collection.objects.link(root)
    o.parent = root
    for e in eyes:
        e.parent = root
    root.location = offset
    root.scale = (k, k, k)
    return root, info


def setup(res, samples, cam_target, cam_dist, ortho_width=None):
    scn = bpy.context.scene
    scn.render.engine = 'CYCLES'
    scn.cycles.samples = samples
    scn.cycles.use_denoising = False   # bản Blender trên máy dựng không có OpenImageDenoise
    scn.render.resolution_x = res[0]
    scn.render.resolution_y = res[1]
    try:
        scn.view_settings.view_transform = 'AgX'
    except Exception:
        scn.view_settings.view_transform = 'Filmic'
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.78, 0.86, 0.96, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    scn.world = world
    bpy.ops.mesh.primitive_plane_add(size=60)
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground")
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.42, 0.6, 0.32, 1)
    gm.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    ground.data.materials.append(gm)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.data.energy = 3.0
    sun.data.angle = math.radians(8)
    sun.rotation_euler = (math.radians(48), math.radians(8), math.radians(-30))
    scn.collection.objects.link(sun)
    fill = bpy.data.objects.new("fill", bpy.data.lights.new("fill", 'AREA'))
    fill.data.energy = 150
    fill.data.size = 4
    fill.location = (3, -4, 2.5)
    fill.rotation_euler = (math.radians(65), 0, math.radians(35))
    scn.collection.objects.link(fill)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scn.collection.objects.link(cam)
    if ortho_width:
        cam.data.type = 'ORTHO'
        cam.data.ortho_scale = ortho_width
    else:
        cam.data.lens = 60
    view = os.environ.get("PAWFIT_VIEW", "34")   # 34 = 3/4 trước-trái (mặc định), side = nhìn ngang từ bên trái thú (xem dáng đi / vồ)
    dirs = {"side": (1.0, -0.12, 0.22), "top": (0.06, -0.3, 1.0), "front": (0.2, -1.0, 0.22)}
    d = Vector(dirs.get(view, (0.55, -1.0, 0.42))).normalized() * cam_dist
    cam.location = cam_target + d
    cam.rotation_euler = (cam_target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scn.camera = cam


def frame(root, info):
    """Khung camera vừa 1 con (theo hộp bao lưới)."""
    bpy.context.view_layer.update()
    pts = []
    for o in root.children:
        if o.type == 'MESH':
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return (lo + hi) * 0.5, (hi - lo).length


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    folder, names, out = argv[0], argv[1], argv[2]
    size = int(argv[3]) if len(argv) > 3 else 420
    samples = int(argv[4]) if len(argv) > 4 else 40
    if names == "all":
        names = [x["file"] for x in json.load(open(os.path.join(folder, "index.json"), encoding="utf-8"))]
    else:
        names = names.split(",")
    os.makedirs(out, exist_ok=True)
    for n in names:
        clear()
        mat = skin_material()
        root, info = import_creature(folder, n, Vector((0, 0, 0)), mat)
        center, diag = frame(root, info)
        wide = 1.0 if os.environ.get("PAWFIT_VIEW", "34") in ("side", "top") else 0.82   # nhìn ngang / từ trên: thú dài, để khung rộng hơn
        setup((size, size), samples, center, 30, ortho_width=diag * wide)
        bpy.context.scene.render.filepath = os.path.join(out, n + ".png")
        bpy.ops.render.render(write_still=True)


main()
