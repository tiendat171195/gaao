# -*- coding: utf-8 -*-
"""
garden_fit_test.py — Tự kiểm chế độ "fit" của garden_slots.py bằng 3 model giả kiểu tool AI (GLB, lệch cỡ ×37, lệch gốc, có texture
đóng gói): cây tán lệch, nhà cửa nhìn ra trước (+Z glTF), thanh rào nằm dọc sai trục. Sau khi fit, nạp lại FBX và soát:
cỡ đúng ô, gốc đúng chỗ, cửa nhà nhìn +X Unity, thanh rào chạy dọc X, texture nằm trong FBX, có mốc chim đậu / đèn lồng.

    blender -b --factory-startup -P Tools/Blender/garden_fit_test.py -- out/garden_slots/slots.json out/garden_fit_test
"""

import bpy
import json
import math
import os
import subprocess
import sys
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))


def b2u(v):
    return Vector((-v[0], v[2], -v[1]))


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def textured(name, rgb):
    img = bpy.data.images.new(name + "_tex", 32, 32)
    px = []
    for y in range(32):
        for x in range(32):
            k = 0.75 + 0.25 * (((x // 4) + (y // 4)) % 2)
            px.extend((rgb[0] * k, rgb[1] * k, rgb[2] * k, 1.0))
    img.pixels = px
    img.pack()   # như GLB từ tool AI: ảnh nằm trong file
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    return m


def finish(objs, path, scale, loc, rot_z):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.scale = (scale, scale, scale)
    ob.location = loc
    ob.rotation_euler = (0.0, 0.0, math.radians(rot_z))
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB')


def make_tree(path):
    clear()
    bpy.ops.mesh.primitive_cylinder_add(radius=0.12, depth=1.3, location=(0, 0, 0.65))
    trunk = bpy.context.active_object
    trunk.data.materials.append(textured("Bark", (0.4, 0.28, 0.18)))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4, radius=0.95, location=(0.45, 0.2, 1.8))   # tán lệch sang 1 bên
    crown = bpy.context.active_object
    crown.data.materials.append(textured("Leaf", (0.25, 0.55, 0.2)))
    finish([trunk, crown], path, 37.0, (5.0, -3.0, 2.0), 0.0)   # tool AI hay xuất to / lệch gốc


def make_dense_tree(path):
    """Kiểu Hunyuan3D chưa Simplify: ~20.000 tam giác (gấp 4 ngân sách), 1 ảnh màu, đỉnh tách dọc mép UV, có ảnh kim loại → fit phải chuyển texture."""
    clear()
    bpy.ops.mesh.primitive_cylinder_add(vertices=64, radius=0.25, depth=1.4, location=(0, 0, 0.7))
    trunk = bpy.context.active_object
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=6, radius=1.4, location=(0, 0, 2.2))
    crown = bpy.context.active_object
    for o in (trunk, crown):
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project()
        bpy.ops.object.mode_set(mode='OBJECT')
    m = textured("Dense", (0.25, 0.55, 0.2))
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Metallic"].default_value = 1.0   # như ảnh metallic của Hunyuan: chuyển màu không được ra đen
    trunk.data.materials.append(m)
    crown.data.materials.append(m)
    finish([trunk, crown], path, 1.0, (0.0, 0.0, 0.0), 0.0)


def make_house(path):
    clear()
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.8))
    body = bpy.context.active_object
    body.scale = (2.2, 1.8, 1.6)
    body.data.materials.append(textured("Wall", (0.75, 0.62, 0.45)))
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=1.8, depth=1.1, location=(0, 0, 2.15))
    roof = bpy.context.active_object
    roof.rotation_euler = (0, 0, math.radians(45))
    roof.data.materials.append(textured("Roof", (0.7, 0.3, 0.25)))
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.2, -0.95, 0.55))   # cửa ở mặt trước (-Y Blender = +Z glTF)
    door = bpy.context.active_object
    door.scale = (0.6, 0.12, 1.1)
    door.data.materials.append(textured("Door", (0.35, 0.2, 0.12)))
    for o in (body, roof, door):
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        o.select_set(False)
    finish([body, roof, door], path, 1.0, (0.0, 0.0, 0.0), 0.0)


def make_rails(path):
    clear()
    objs = []
    for z in (0.3, 0.75):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, z))
        o = bpy.context.active_object
        o.scale = (0.05, 2.4, 0.09)   # chạy dọc Y Blender (= Z Unity) — sai trục, script phải tự xoay
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        o.data.materials.append(textured("Wood", (0.6, 0.45, 0.3)))
        objs.append(o)
    finish(objs, path, 100.0, (0.0, 0.0, 0.0), 0.0)   # xuất theo cm


def fit(src, slot, out, slots_json, extra=()):
    cmd = [bpy.app.binary_path, "-b", "--factory-startup", "-P", os.path.join(HERE, "garden_slots.py"), "--",
           "fit", src, slot, out, slots_json] + list(extra)
    r = subprocess.run(cmd, capture_output=True, text=True)
    lines = [l for l in r.stdout.splitlines() if l.startswith(("Nhà", "Giảm", "Chuyển", "Cây:", "  mốc", "CẢNH BÁO", "FIT_OK")) or slot + ":" in l]
    for l in lines:
        print("   ", l)
    return "FIT_OK" in r.stdout


def load(path):
    clear()
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    marks = {o.name.split(".")[0]: b2u(o.matrix_world.translation) for o in bpy.context.scene.objects if o.type == 'EMPTY'}
    pts = []
    for o in meshes:
        mw = o.matrix_world
        pts.extend(b2u(mw @ v.co) for v in o.data.vertices)
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
    packed = any(img.packed_file is not None or img.has_data for img in bpy.data.images if img.size[0] > 0)
    return meshes, marks, mn, mx, tris, packed


def mat_center(meshes, name):
    acc, n = Vector((0, 0, 0)), 0
    for o in meshes:
        idx = [i for i, s in enumerate(o.material_slots) if s.material and s.material.name.startswith(name)]
        mw = o.matrix_world
        for p in o.data.polygons:
            if p.material_index in idx:
                acc += b2u(mw @ p.center)
                n += 1
    return acc / max(n, 1), n


def main():
    slots_json, work = ARGS[0], ARGS[1]
    os.makedirs(work, exist_ok=True)
    with open(slots_json, encoding="utf-8") as fh:
        cat = {s["name"]: s for s in json.load(fh)["slots"]}
    bad = []

    def check(name, ok, why):
        print("  %s %s" % ("ĐẠT " if ok else "SAI ", why))
        if not ok:
            bad.append(name + ": " + why)

    # 1) cây: cao đúng ô, gốc thân ở (0, 0), chân chạm đáy chuẩn, ≤ ngân sách, texture trong FBX, 3 chỗ chim đậu 1–3.6 m
    make_tree(os.path.join(work, "ai_tree.glb"))
    print("Cây (GLB ×37, tán lệch):")
    ok = fit(os.path.join(work, "ai_tree.glb"), "Tree_Oak", os.path.join(work, "Tree_Oak.fbx"), slots_json)
    check("tree", ok, "fit chạy xong")
    meshes, marks, mn, mx, tris, packed = load(os.path.join(work, "Tree_Oak.fbx"))
    std = cat["Tree_Oak"]
    check("tree", abs((mx.y - mn.y) - std["size"][1]) < 0.02, "cao %.2f m (chuẩn %.2f)" % (mx.y - mn.y, std["size"][1]))
    check("tree", abs(mn.y - std["min"][1]) < 0.02, "đáy y = %.3f (chuẩn %.3f)" % (mn.y, std["min"][1]))
    trunk, n = mat_center(meshes, "Bark")
    check("tree", n > 0 and math.hypot(trunk.x, trunk.z) < 0.05, "thân cây ở gốc (lệch %.3f m) dù tán lệch" % math.hypot(trunk.x, trunk.z))
    check("tree", tris <= std["budget"], "%d tam giác (ngân sách %d)" % (tris, std["budget"]))
    check("tree", packed, "texture nằm trong FBX")
    perches = [p for k, p in marks.items() if k.startswith("Perch")]
    check("tree", len(perches) == 3 and all(1.0 <= p.y <= 3.6 for p in perches), "%d chỗ chim đậu, cao %s m" % (
        len(perches), ", ".join("%.2f" % p.y for p in perches)))

    # 2) nhà: cửa (mặt trước glTF) phải nhìn +X Unity, có Anchor_Lamp ở mặt trước
    make_house(os.path.join(work, "ai_house.glb"))
    print("Nhà (GLB, cửa nhìn ra trước):")
    ok = fit(os.path.join(work, "ai_house.glb"), "House_FoodHut", os.path.join(work, "House_FoodHut.fbx"), slots_json)
    check("house", ok, "fit chạy xong")
    meshes, marks, mn, mx, tris, packed = load(os.path.join(work, "House_FoodHut.fbx"))
    door, n = mat_center(meshes, "Door")
    check("house", n > 0 and door.x > 0.5 * mx.x and door.x > 2.0 * abs(door.z), "cửa ở (%.2f, %.2f, %.2f) — phía +X (mép mái %.2f)" % (
        door.x, door.y, door.z, mx.x))
    lamp = marks.get("Anchor_Lamp")
    check("house", lamp is not None and abs(lamp.x - door.x) < 0.3 and 0.5 < lamp.y < 2.0, "Anchor_Lamp %s sát tường trước" % (
        "(%.2f, %.2f, %.2f)" % tuple(lamp) if lamp else "thiếu"))
    check("house", abs((mx.y - mn.y) - cat["House_FoodHut"]["size"][1]) < 0.02, "cao %.2f m" % (mx.y - mn.y))

    # 3) thanh rào: file theo cm, nằm dọc Z → xoay về dọc X, đầu trái ở Min.X của ô
    make_rails(os.path.join(work, "ai_rails.glb"))
    print("Thanh rào (GLB theo cm, sai trục):")
    ok = fit(os.path.join(work, "ai_rails.glb"), "Fence_Rails", os.path.join(work, "Fence_Rails.fbx"), slots_json)
    check("rails", ok, "fit chạy xong")
    meshes, marks, mn, mx, tris, packed = load(os.path.join(work, "Fence_Rails.fbx"))
    std = cat["Fence_Rails"]
    check("rails", (mx.x - mn.x) > 4.0 * (mx.z - mn.z), "chạy dọc X: %.2f × %.2f m" % (mx.x - mn.x, mx.z - mn.z))
    check("rails", abs(mn.x - std["min"][0]) < 0.02, "đầu trái x = %.3f (chuẩn %.3f)" % (mn.x, std["min"][0]))

    # 4) cây dày kiểu Hunyuan (~20.000 tam giác, có ảnh): tự chuyển texture sang lưới đã giảm, ảnh mới có màu (không đen), ≤ ngân sách
    make_dense_tree(os.path.join(work, "ai_dense.glb"))
    print("Cây dày (kiểu Hunyuan chưa Simplify):")
    ok = fit(os.path.join(work, "ai_dense.glb"), "Tree_Oak", os.path.join(work, "Tree_Dense.fbx"), slots_json)
    check("dense", ok, "fit chạy xong")
    meshes, marks, mn, mx, tris, packed = load(os.path.join(work, "Tree_Dense.fbx"))
    std = cat["Tree_Oak"]
    check("dense", tris <= std["budget"], "%d tam giác (ngân sách %d)" % (tris, std["budget"]))
    imgs = [i for i in bpy.data.images if i.size[0] > 0]
    mean = [0.0, 0.0, 0.0]
    if imgs:
        px = imgs[0].pixels[:]
        n = len(px) // 4
        mean = [sum(px[c::4]) / n for c in range(3)]
    check("dense", packed and imgs and mean[1] > 0.15 and mean[1] > mean[0],
          "ảnh chuyển sang có màu lá (RGB trung bình %.2f %.2f %.2f)" % tuple(mean))

    print("FIT_TEST_OK" if not bad else "FIT_TEST_FAIL " + " | ".join(bad))
    sys.exit(0 if not bad else 1)


main()
