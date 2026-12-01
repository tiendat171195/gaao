"""
Phase 19 · Dựng thú từ "bản vẽ kỹ thuật" (JSON do Tools/SpeciesPreview xuất từ SpeciesBlueprint) trong Blender.

  preview : ảnh xem trước PNG (mỗi file JSON 1 ảnh)
  fbx     : FBX mẫu cho Unity — xương = Empty đúng TÊN CHUẨN (SpeciesBones), bộ phận = mesh khối cứng gắn vào xương.
            Đây cũng là KHUÔN để ráp model đẹp làm bằng tool gen 3D sau này (xem Docs/SPECIES_SPEC.md).

Chạy (đứng ở gốc repo):
  dotnet run --project Tools/SpeciesPreview -- out/species_json
  blender -b --factory-startup --python Tools/Blender/species_kit.py -- preview out/species_json/*.json out/species_png [cycles]
  blender -b --factory-startup --python Tools/Blender/species_kit.py -- fbx out/species_json/tiger_fire.json ... out/species_fbx

Quy ước toạ độ: JSON theo Unity (mét, +Y lên, +Z hướng mặt, Euler độ thứ tự Z -> X -> Y).
  preview: (x, y, z)_Unity -> (x, z, y)_Blender (thú nhìn về +Y của Blender, camera đặt phía trước). R_b = S · R_u · S.
  fbx    : (x, y, z)_Unity -> (-x, -z, y)_Blender = thú nhìn về -Y (mặt trước của Blender, bên phải thú = -X), rồi xuất FBX
           Forward -Z / Up Y + nướng phép đổi trục (bake_space_transform) => vào Unity: +Z hướng mặt, xương KHÔNG xoay.
           Model đẹp làm sau trong Blender cũng đặt như vậy và xuất cùng thiết lập (xem Docs/SPECIES_SPEC.md).
"""
import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

S = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
# FBX: (x, y, z) -> (-x, -z, y) (= xoay 180° quanh Z sau S); M trực giao nên M^-1 = M^T
M_FBX = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
_mode = {"fbx": False}
BAKE = os.environ.get("PAWFIT_FBX_BAKE", "0") == "1"   # thử nghiệm: nướng phép đổi trục vào dữ liệu


def srgb_to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def hex_rgb(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


def unity_rot(e):
    """Quaternion.Euler(x, y, z) của Unity = Ry · Rx · Rz (ma trận chuẩn)."""
    rx = Matrix.Rotation(math.radians(e[0]), 4, 'X')
    ry = Matrix.Rotation(math.radians(e[1]), 4, 'Y')
    rz = Matrix.Rotation(math.radians(e[2]), 4, 'Z')
    return ry @ rx @ rz


def u2b(v):
    if _mode["fbx"]:
        return Vector((-v[0], -v[2], v[1]))
    return Vector((v[0], v[2], v[1]))


def conv(mu):
    """Đổi ma trận 4x4 từ hệ Unity sang hệ Blender đang dùng."""
    if _mode["fbx"]:
        return M_FBX @ mu @ M_FBX.transposed()
    return S @ mu @ S


_unit = {}


def unit_mesh(shape):
    """Khối đơn vị theo đúng quy ước SpeciesBlueprint (trục Y của Unity = trục Z ở đây)."""
    if shape in _unit:
        return _unit[shape]
    me = bpy.data.meshes.new("unit_" + shape)
    bm = bmesh.new()
    if shape == 'Sphere':
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=0.5)
    elif shape == 'Capsule':   # như capsule của Unity: bán kính 0,5, cao 2
        bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=9, radius=0.5)
        for v in bm.verts:
            v.co.z += 0.5 if v.co.z > 0 else -0.5
    elif shape in ('Cylinder', 'Disc'):   # như cylinder của Unity: bán kính 0,5, cao 2, tâm ở giữa
        bmesh.ops.create_cone(bm, cap_ends=True, segments=18, radius1=0.5, radius2=0.5, depth=2.0)
    elif shape == 'Cone':   # đáy ở z = 0, chóp ở z = 1
        bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.5, radius2=0.0, depth=1.0)
        for v in bm.verts:
            v.co.z += 0.5
    else:   # Box
        bmesh.ops.create_cube(bm, size=1.0)
    bm.to_mesh(me)
    bm.free()
    if shape in ('Sphere', 'Capsule', 'Cone', 'Cylinder'):
        for p in me.polygons:
            p.use_smooth = shape != 'Cylinder' or True
    _unit[shape] = me
    return me


_mats = {}


def material(hexcol, glow):
    key = (hexcol, glow)
    if key in _mats:
        return _mats[key]
    m = bpy.data.materials.new("mat_" + hexcol.lstrip('#') + ("_glow" if glow else ""))
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    r, g, b = (srgb_to_linear(c) for c in hex_rgb(hexcol))
    bsdf.inputs["Base Color"].default_value = (r, g, b, 1.0)
    bsdf.inputs["Roughness"].default_value = 0.55
    if glow:
        bsdf.inputs["Emission Color"].default_value = (r, g, b, 1.0)
        bsdf.inputs["Emission Strength"].default_value = 2.5
    m.diffuse_color = (r, g, b, 1.0)
    _mats[key] = m
    return m


def build(bp, root_scale=None):
    """Dựng 1 con từ bản vẽ: trả Empty gốc."""
    bones = {}
    for b in bp["bones"]:
        e = bpy.data.objects.new(b["name"], None)
        e.empty_display_type = 'PLAIN_AXES'
        e.empty_display_size = 0.03
        bpy.context.scene.collection.objects.link(e)
        bones[b["name"]] = e
    for b in bp["bones"]:
        e = bones[b["name"]]
        if b["parent"]:
            e.parent = bones[b["parent"]]
        e.location = u2b(b["pos"])
    for p in bp["parts"]:
        shape = p["shape"]
        me = unit_mesh(shape).copy()
        o = bpy.data.objects.new(p["name"], me)
        bpy.context.scene.collection.objects.link(o)
        o.data.materials.append(material(p["color"], p["glow"]))
        sx, sy, sz = p["size"]
        if shape in ('Capsule', 'Cylinder', 'Disc'):
            sy = max(sy, 0.004) * 0.5
        mu = Matrix.Translation(Vector(p["pos"])) @ unity_rot(p["euler"]) @ Matrix.Diagonal((sx, sy, sz, 1.0))
        o.parent = bones[p["bone"]]
        o.matrix_basis = conv(mu)
    root = bones["root"]
    k = bp["scale"] if root_scale is None else root_scale
    root.scale = (k, k, k)
    return root


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _unit.clear()
    _mats.clear()


def setup_preview(scale, cycles):
    scn = bpy.context.scene
    scn.render.resolution_x = 640
    scn.render.resolution_y = 640
    if cycles:
        scn.render.engine = 'CYCLES'
        scn.cycles.samples = 48
        scn.cycles.use_denoising = False
    else:
        scn.render.engine = 'BLENDER_WORKBENCH'
        scn.display.shading.light = 'STUDIO'
        scn.display.shading.color_type = 'MATERIAL'
        scn.display.shading.show_shadows = True
        scn.display.shading.show_cavity = True
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.82, 0.88, 0.95, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.9
    scn.world = world
    bpy.ops.mesh.primitive_plane_add(size=30)
    ground = bpy.context.active_object
    gm = bpy.data.materials.new("ground")
    gm.diffuse_color = (0.55, 0.68, 0.45, 1)
    gm.use_nodes = True
    gm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.32, 0.5, 0.25, 1)
    ground.data.materials.append(gm)
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.data.energy = 3.2
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-35))
    scn.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 50
    scn.collection.objects.link(cam)
    k = max(0.6, scale)
    cam.location = (1.9 * k, 2.5 * k, 1.25 * k)
    target = Vector((0, 0, 0.42 * k))
    d = target - cam.location
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scn.camera = cam


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    mode = argv[0]
    cycles = argv[-1] == "cycles"
    if cycles:
        argv = argv[:-1]
    files, out = argv[1:-1], argv[-1]
    os.makedirs(out, exist_ok=True)
    for f in files:
        if not f.endswith(".json") or f.endswith("index.json"):
            continue
        with open(f, encoding="utf-8") as fh:
            bp = json.load(fh)
        clear()
        _mode["fbx"] = mode == "fbx"
        if mode == "preview":
            build(bp)
            setup_preview(bp["scale"], cycles)
            bpy.context.scene.render.filepath = os.path.join(out, bp["file"] + ".png")
            bpy.ops.render.render(write_still=True)
            print("PREVIEW_OK", bp["file"], bp["name"])
        else:
            root = build(bp, 1.0)   # FBX mẫu: cỡ chuẩn Adult (game tự phóng theo giai đoạn / gene cỡ)
            bpy.ops.object.select_all(action='DESELECT')
            for o in bpy.context.scene.objects:
                o.select_set(True)
            path = os.path.join(out, "PawFit_" + bp["file"] + ".fbx")
            bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=False,
                                     add_leaf_bones=False, bake_anim=False, mesh_smooth_type='FACE', apply_scale_options='FBX_SCALE_ALL',
                                     axis_forward='-Z', axis_up='Y', apply_unit_scale=True, bake_space_transform=BAKE)
            print("FBX_OK", path, len(bp["bones"]), "xương", len(bp["parts"]), "bộ phận")
            _ = root


main()
