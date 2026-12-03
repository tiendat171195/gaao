# -*- coding: utf-8 -*-
"""
garden_slots.py — Khuôn FBX cho 26 ô model cảnh vật vườn (Phase 21.6) + đưa model của bạn (tool AI, tự làm) về đúng chuẩn game.
Chuẩn từng ô: Docs/GARDEN_SPEC.md. Đứng ở gốc repo:

1) Dựng khuôn (đúng lưới bản code: cỡ, gốc, trục, mốc nhà, chỗ chim đậu) + kiểm lại FBX + ảnh xem trước từng ô:
    dotnet run --project Tools/GardenPreview -c Release -- --slots out/garden_slots
    blender -b --factory-startup -P Tools/Blender/garden_slots.py -- templates out/garden_slots Tools/Blender/garden_templates [out/garden_slots_png]
    python3 Tools/Blender/garden_sheet.py out/garden_slots out/garden_slots_png Docs/art/16_phase21_khuon_canh_vat.jpg

2) Đưa 1 model về chuẩn của ô (GLB / glTF / FBX / OBJ từ tool AI): xoay đứng, co về cỡ chuẩn, đặt gốc đúng chỗ, giảm tam giác
   cho vừa ngân sách, xuất FBX đúng thiết lập — thả thẳng vào Assets/PawFit/Resources/Garden/Models/:
    blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit cay_soi.glb Tree_Oak out/Tree_Oak.fbx Tools/Blender/garden_templates/slots.json
        [--front front|back|left|right] [--turn 90] [--up z] [--no-decimate] [--keep-size]
   --front: mặt trước (cửa nhà) của model khi xem ở góc chính diện (Front) của tool; nhà mặc định "front" (đa số tool AI) → cửa nhìn +X.
   --up z : file dựng trục Z lên (model nạp vào bị nằm). Mốc Anchor_* / Perch_* có sẵn trong file được giữ; nhà / cây thiếu mốc
            thì script tự đặt (đèn lồng, bậc cửa, ống khói / 3 chỗ chim đậu). Texture được nhúng trong FBX.

3) Xuất model bạn đang làm trong Blender (file .blend) đúng thiết lập + soát cỡ so với ô:
    blender -b nha_go.blend -P Tools/Blender/garden_slots.py -- export House_FoodHut out/House_FoodHut.fbx Tools/Blender/garden_templates/slots.json

Tọa độ: Unity (x phải, y lên, z vào trong) -> Blender (x, y, z) = (-x, -z, y) như các script Phase 19–21. Phép đổi này là soi gương
nên tam giác phải đảo chiều quấn. FBX xuất: Forward -Z, Up Y, FBX All, Apply Unit, không "Apply Transform"; màu đỉnh LINEAR (Unity đọc nguyên số).
"""

import bpy
import json
import math
import os
import shutil
import sys
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def u2b(v):
    return Vector((-v[0], -v[2], v[1]))


def b2u(v):
    return Vector((-v[0], v[2], -v[1]))


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


# ---------------------------------------------------------------------------------------------- vật liệu

def attr_node(nt, name="Col"):
    n = nt.nodes.new("ShaderNodeAttribute")
    n.attribute_name = name
    return n


def material(kind, leaf_img, preview=False):
    """Vật liệu khuôn: tên PawFit_<loại> (game đổi sang vật liệu của vườn khi nạp), trong Blender xem gần giống game.
    preview=True (chỉ để render ảnh): lá cho ánh sáng xuyên qua như shader lá 2 mặt của game, khỏi đen mặt sau."""
    name = "PawFit_" + kind
    m = bpy.data.materials.get(name)
    if m is not None:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    col = attr_node(nt)
    bsdf.inputs["Roughness"].default_value = 0.75
    if kind == "Foliage" and not preview:
        # FBX chỉ chở ảnh nối thẳng vào Base Color / Alpha: khuôn mở trong Blender / tool khác vẫn thấy hình lá (màu lá nằm ở màu đỉnh)
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = leaf_img
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        m.blend_method = 'CLIP'
        m.alpha_threshold = 0.45
        m.shadow_method = 'CLIP'
    elif kind == "Foliage":
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = leaf_img
        uv = nt.nodes.new("ShaderNodeUVMap")
        uv.uv_map = "UVMap"
        nt.links.new(uv.outputs["UV"], tex.inputs["Vector"])
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs[0].default_value = 1.0
        nt.links.new(col.outputs["Color"], mix.inputs[6])
        nt.links.new(tex.outputs["Color"], mix.inputs[7])
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        cut = nt.nodes.new("ShaderNodeMath")   # cắt alpha 0,45 như shader lá của game (Cycles không có chế độ CLIP)
        cut.operation = 'GREATER_THAN'
        cut.inputs[1].default_value = 0.45
        nt.links.new(tex.outputs["Alpha"], cut.inputs[0])
        nt.links.new(cut.outputs[0], bsdf.inputs["Alpha"])
        if preview:   # (luôn đúng ở nhánh này) lá cho ánh sáng xuyên qua
            out = nt.nodes.get("Material Output")
            tr = nt.nodes.new("ShaderNodeBsdfTranslucent")
            nt.links.new(mix.outputs[2], tr.inputs["Color"])
            both = nt.nodes.new("ShaderNodeMixShader")
            both.inputs[0].default_value = 0.4
            nt.links.new(bsdf.outputs[0], both.inputs[1])
            nt.links.new(tr.outputs[0], both.inputs[2])
            hole = nt.nodes.new("ShaderNodeBsdfTransparent")
            cutout = nt.nodes.new("ShaderNodeMixShader")
            nt.links.new(cut.outputs[0], cutout.inputs[0])
            nt.links.new(hole.outputs[0], cutout.inputs[1])
            nt.links.new(both.outputs[0], cutout.inputs[2])
            nt.links.new(cutout.outputs[0], out.inputs["Surface"])
        m.blend_method = 'CLIP'
        m.alpha_threshold = 0.45
        m.shadow_method = 'CLIP'
    else:
        nt.links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
        if kind == "Glow":
            nt.links.new(col.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 1.2
    return m


def load_leaf(folder):
    path = os.path.join(folder, "LeafAtlas.png")
    if not os.path.exists(path):
        return None
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = 'sRGB'
    return img


# ---------------------------------------------------------------------------------------------- dựng khuôn từ dữ liệu bản code

def build_template(data, leaf_img, preview=False):
    """1 object lưới (mỗi vật liệu 1 phần) + Empty mốc (Anchor_*) / chỗ đậu (Perch_*) làm con. Trả (object, [empty])."""
    name = data["slot"]
    verts, nrms, cols, uvs, exs, faces, fmat = [], [], [], [], [], [], []
    seen, skipped = set(), 0
    me = bpy.data.meshes.new(name)
    for pi, part in enumerate(data["parts"]):
        me.materials.append(material(part["mat"], leaf_img, preview))
        P, N, C, UV, E, T = part["pos"], part["nrm"], part["col"], part["uv"], part["extra"], part["tris"]
        base = len(verts)
        for i in range(len(P) // 3):
            verts.append(u2b(P[3 * i:3 * i + 3]))
            nrms.append(u2b(N[3 * i:3 * i + 3]).normalized())
            cols.append(C[4 * i:4 * i + 4])
            uvs.append(UV[2 * i:2 * i + 2])
            exs.append(E[4 * i:4 * i + 4])
        for j in range(0, len(T), 3):
            f = (base + T[j], base + T[j + 2], base + T[j + 1])   # soi gương → đảo chiều quấn
            key = tuple(sorted(f))
            if len(set(f)) < 3 or key in seen:   # tam giác suy biến / trùng: Blender không nhận
                skipped += 1
                continue
            seen.add(key)
            faces.append(f)
            fmat.append(pi)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.polygons.foreach_set("material_index", fmat)
    me.polygons.foreach_set("use_smooth", [True] * len(faces))
    lv = [0] * len(me.loops)
    me.loops.foreach_get("vertex_index", lv)
    flat = []
    for vi in lv:
        flat.extend(cols[vi])
    ca = me.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
    ca.data.foreach_set("color", flat)
    for layer, pick in (("UVMap", lambda vi: uvs[vi]), ("Extra_xy", lambda vi: exs[vi][0:2]), ("Extra_zw", lambda vi: exs[vi][2:4])):
        uvl = me.uv_layers.new(name=layer)
        flat = []
        for vi in lv:
            flat.extend(pick(vi))
        uvl.data.foreach_set("uv", flat)
    me.uv_layers.active = me.uv_layers["UVMap"]
    if hasattr(me, "use_auto_smooth"):
        me.use_auto_smooth = True   # Blender 4.0: cần bật để giữ pháp tuyến riêng
    me.normals_split_custom_set_from_vertices([tuple(n) for n in nrms])
    me.update()
    ob = bpy.data.objects.new(name, me)
    ob["skipped_tris"] = skipped
    bpy.context.scene.collection.objects.link(ob)
    empties = []
    for k, v in sorted(data.get("anchors", {}).items()):
        empties.append(make_empty(k, u2b(v), ob, 0.12))
    for i, v in enumerate(data.get("perches", [])):
        empties.append(make_empty("Perch_%d" % (i + 1), u2b(v), ob, 0.08))
    return ob, empties


def make_empty(name, loc, parent, size):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = 'SPHERE'
    e.empty_display_size = size
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    e.location = loc
    return e


# ---------------------------------------------------------------------------------------------- xuất / kiểm FBX

def export_fbx(path, objs, embed=False):
    """embed=True: nhét texture vào trong FBX (1 file, Unity tự đọc) — dùng cho model ngoài;
    False: chỉ ghi tên ảnh, không đường dẫn máy dựng (khuôn: LeafAtlas.png nằm cạnh FBX)."""
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if not embed:
        names_only()
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'EMPTY', 'MESH'}, use_mesh_modifiers=True,
                             mesh_smooth_type='FACE', colors_type='LINEAR', apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', apply_unit_scale=True, bake_space_transform=False,
                             add_leaf_bones=False, bake_anim=False, use_custom_props=False,
                             path_mode='COPY' if embed else 'STRIP', embed_textures=embed)


def names_only():
    """Bộ xuất FBX của Blender luôn ghi thêm đường dẫn tuyệt đối của ảnh (thư mục máy dựng khuôn): chỉ giữ tên file, để FBX khuôn
    đưa sang máy khác vẫn tìm ảnh cạnh nó (Unity / Blender đọc RelativeFilename)."""
    try:
        import io_scene_fbx.export_fbx_bin as fbx_bin
    except ImportError:
        return
    orig = getattr(fbx_bin, "_gen_vid_path", None)
    if orig is None or getattr(orig, "_pawfit", False):
        return

    def rel(img, scene_data):
        _abs, r = orig(img, scene_data)
        return r, r

    rel._pawfit = True
    fbx_bin._gen_vid_path = rel


def tri_count(objs):
    n = 0
    for o in objs:
        if o.type == 'MESH':
            for p in o.data.polygons:
                n += len(p.vertices) - 2
    return n


def bounds_unity(objs):
    """Khung bao (min, max) của các lưới, đổi ra tọa độ Unity (khung món)."""
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o.type != 'MESH':
            continue
        mw = o.matrix_world
        for v in o.data.vertices:
            u = b2u(mw @ v.co)
            mn = Vector((min(mn.x, u.x), min(mn.y, u.y), min(mn.z, u.z)))
            mx = Vector((max(mx.x, u.x), max(mx.y, u.y), max(mx.z, u.z)))
    return mn, mx


def reimport_check(path, data, skipped=0):
    """Nạp lại FBX vừa xuất (như Unity đọc): khung bao + tam giác + mốc phải khớp dữ liệu bản code."""
    clear()
    bpy.ops.import_scene.fbx(filepath=path)
    objs = list(bpy.context.scene.objects)
    mn, mx = bounds_unity(objs)
    want_mn, want_mx = Vector(data["min"]), Vector(data["max"])
    err = max(max(abs(a - b) for a, b in zip(mn, want_mn)), max(abs(a - b) for a, b in zip(mx, want_mx)))
    tris = tri_count(objs)
    want_tris = sum(len(p["tris"]) // 3 for p in data["parts"]) - skipped
    names = {o.name.split(".")[0] for o in objs if o.type == 'EMPTY'}
    want_names = set(data.get("anchors", {}).keys()) | {"Perch_%d" % (i + 1) for i in range(len(data.get("perches", [])))}
    missing = sorted(want_names - names)
    mats = sorted({s.material.name.split(".")[0] for o in objs if o.type == 'MESH' for s in o.material_slots if s.material})
    if "PawFit_Foliage" in mats and not any(im.name.startswith("LeafAtlas") and im.has_data for im in bpy.data.images):
        missing.append("ảnh LeafAtlas.png cạnh FBX")
    ok = err < 0.004 and tris == want_tris and not missing
    print("%s %-18s khung %.2f × %.2f × %.2f m (lệch %.4f m), %d tam giác%s, %d mốc, vật liệu %s%s" % (
        "FBX_OK  " if ok else "FBX_FAIL", data["slot"], mx.x - mn.x, mx.y - mn.y, mx.z - mn.z, err, tris,
        " (bỏ %d tam giác suy biến)" % skipped if skipped else "", len(names),
        ", ".join(mats), "" if not missing else ", THIẾU " + ", ".join(missing)))
    return ok


# ---------------------------------------------------------------------------------------------- ảnh xem trước

def emit_mat(name, rgb):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (rgb[0], rgb[1], rgb[2], 1.0)
    em.inputs["Strength"].default_value = 1.6
    nt.links.new(em.outputs[0], out.inputs[0])
    return m


def gizmo(size):
    """Mũi tên trục tại gốc món: đỏ = +X Unity (cửa nhà / thanh rào chạy về phía này), xanh lá = +Y (lên), xanh dương = +Z Unity."""
    objs = []
    for axis, rgb in (((1, 0, 0), (0.9, 0.12, 0.1)), ((0, 1, 0), (0.15, 0.75, 0.2)), ((0, 0, 1), (0.15, 0.35, 0.95))):
        d = u2b(axis)
        bpy.ops.mesh.primitive_cylinder_add(radius=size * 0.035, depth=size, location=d * (size * 0.5))
        o = bpy.context.active_object
        o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        o.data.materials.append(emit_mat("Axis_%d%d%d" % axis, rgb))
        o.visible_shadow = False
        objs.append(o)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=size * 0.07, location=(0, 0, 0))
    o = bpy.context.active_object
    o.data.materials.append(emit_mat("Pivot", (1.0, 1.0, 1.0)))
    o.visible_shadow = False
    objs.append(o)
    return objs


def marker_spheres(empties, size):
    for e in empties:
        bpy.ops.mesh.primitive_uv_sphere_add(radius=size, location=e.matrix_world.translation)
        o = bpy.context.active_object
        o.data.materials.append(emit_mat("Marker_" + ("Perch" if e.name.startswith("Perch") else "Anchor"),
                                         (1.0, 0.8, 0.1) if e.name.startswith("Perch") else (1.0, 0.3, 0.85)))
        o.visible_shadow = False


def render_preview(ob, empties, data, path):
    scn = bpy.context.scene
    scn.render.engine = 'CYCLES'
    scn.cycles.samples = 48
    scn.cycles.use_denoising = False   # bản Blender của Ubuntu không có OpenImageDenoise
    scn.cycles.device = 'CPU'
    scn.render.resolution_x = 420
    scn.render.resolution_y = 420
    scn.render.film_transparent = True
    scn.view_settings.view_transform = 'Standard'
    scn.world = bpy.data.worlds.new("W")
    scn.world.use_nodes = True
    bg = scn.world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.82, 0.86, 0.92, 1.0)
    bg.inputs[1].default_value = 0.5   # màu đỉnh là albedo tuyến tính như trong game: đèn vừa phải cho khỏi cháy trắng
    mn, mx = Vector(data["min"]), Vector(data["max"])   # Unity
    size = mx - mn
    longest = max(size.x, size.y, size.z, 0.05)
    gizmo(max(0.12, longest * 0.32))
    marker_spheres(empties, max(0.02, longest * 0.022))
    # nền hứng bóng
    bpy.ops.mesh.primitive_plane_add(size=longest * 8.0, location=(0, 0, min(0.0, mn.y) - 0.001))
    plane = bpy.context.active_object
    plane.is_shadow_catcher = True
    # đèn
    sun = bpy.data.lights.new("Sun", 'SUN')
    sun.energy = 2.2
    sun.angle = math.radians(4.0)
    so = bpy.data.objects.new("Sun", sun)
    scn.collection.objects.link(so)
    so.rotation_euler = (math.radians(42), 0.0, math.radians(-38))
    # camera nhìn chéo từ phía -Z (Unity, giống camera vườn) lệch sang +X, cao 24°
    cu = Vector(((mn.x + mx.x) * 0.5, (mn.y + mx.y) * 0.5, (mn.z + mx.z) * 0.5))
    az, el = math.radians(38.0), math.radians(24.0)
    dirv = Vector((math.sin(az) * math.cos(el), math.sin(el), -math.cos(az) * math.cos(el)))
    cam = bpy.data.cameras.new("Cam")
    cam.type = 'ORTHO'
    co = bpy.data.objects.new("Cam", cam)
    scn.collection.objects.link(co)
    target = u2b(cu)
    co.location = u2b(cu + dirv * (longest * 6.0))
    co.rotation_euler = (target - co.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    right = co.matrix_world.to_3x3() @ Vector((1, 0, 0))
    up = co.matrix_world.to_3x3() @ Vector((0, 1, 0))
    xs, ys = [], []
    for k in range(8):
        cu_k = Vector((mx.x if k & 1 else mn.x, mx.y if k & 2 else mn.y, mx.z if k & 4 else mn.z))
        q = u2b(cu_k) - target
        xs.append(q.dot(right))
        ys.append(q.dot(up))
    cam.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys), 0.05) * 1.18
    co.location = co.location + right * ((max(xs) + min(xs)) * 0.5) + up * ((max(ys) + min(ys)) * 0.5)
    cam.clip_end = longest * 20.0
    scn.camera = co
    scn.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ---------------------------------------------------------------------------------------------- chế độ chạy

def mode_templates(src, out_dir, png_dir):
    names = [f[:-5] for f in sorted(os.listdir(src)) if f.endswith(".json") and f != "slots.json"]
    os.makedirs(out_dir, exist_ok=True)
    for f in ("LeafAtlas.png", "slots.json"):   # ảnh lá (FBX khuôn trỏ tới, mở Blender thấy lá) + bảng ô (cho chế độ fit / export)
        if os.path.exists(os.path.join(src, f)):
            shutil.copyfile(os.path.join(src, f), os.path.join(out_dir, f))
    bad = 0
    for n in names:
        with open(os.path.join(src, n + ".json"), encoding="utf-8") as fh:
            data = json.load(fh)
        clear()
        leaf = load_leaf(out_dir)
        ob, empties = build_template(data, leaf)
        skipped = ob["skipped_tris"]
        path = os.path.join(out_dir, n + ".fbx")
        export_fbx(path, [ob] + empties)
        if not reimport_check(path, data, skipped):
            bad += 1
        if png_dir:
            os.makedirs(png_dir, exist_ok=True)
            clear()
            leaf = load_leaf(out_dir)
            ob, empties = build_template(data, leaf, preview=True)
            render_preview(ob, empties, data, os.path.join(png_dir, n + ".png"))
    print("TEMPLATES_OK %d ô" % len(names) if bad == 0 else "TEMPLATES_FAIL %d / %d ô" % (bad, len(names)))
    return bad == 0


def load_catalog(path):
    if not path:
        return None
    with open(path, encoding="utf-8") as fh:
        js = json.load(fh)
    return {s["name"]: s for s in js["slots"]}


def report(slot, objs, info):
    mn, mx = bounds_unity(objs)
    size = mx - mn
    tris = tri_count(objs)
    line = "%s: %.2f × %.2f × %.2f m, đáy y = %.2f, %d tam giác" % (slot, size.x, size.y, size.z, mn.y, tris)
    if info:
        std = Vector(info["size"])
        line += " — chuẩn %.2f × %.2f × %.2f, đáy %.2f, ngân sách %d" % (std.x, std.y, std.z, info["min"][1], info["budget"])
        k = max(size.x, size.y, size.z) / max(std.x, std.y, std.z, 1e-4)
        if k > 2.0 or k < 0.5:
            line += "  ← cỡ lệch %.2f lần" % k
        if tris > info["budget"] * 1.5:
            line += "  ← quá ngân sách"
    print(line)


def import_any(path):
    ext = os.path.splitext(path)[1].lower()
    before = set(bpy.data.objects)
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    elif ext == ".obj":
        bpy.ops.wm.obj_import(filepath=path)
    else:
        raise SystemExit("Không đọc được đuôi " + ext + " (dùng .glb / .gltf / .fbx / .obj)")
    return [o for o in bpy.data.objects if o not in before]


ROOTED = ("Tree", "FarTree", "Bush", "Flower", "Reeds", "Mushroom", "FencePost", "GatePost")

# mặt trước (cửa nhà) của file khi xem ở góc chính diện (Front) của tool → góc xoay quanh trục đứng để cửa nhìn +X Unity (= -X Blender)
FRONT_TURN = {"front": -90.0, "back": 90.0, "right": 180.0, "left": 0.0}


def base_center(ob, mn, mx):
    """Tâm chân (gốc thân cây, chân cột, gốc khóm): giữa khung bao của lát đáy thấp nhất (đáy + 6% bề cao), tọa độ Unity (x, z)."""
    lim = mn.y + max(0.02, 0.06 * (mx.y - mn.y))
    lo = Vector((1e9, 0, 1e9))
    hi = Vector((-1e9, 0, -1e9))
    mw = ob.matrix_world
    for v in ob.data.vertices:
        u = b2u(mw @ v.co)
        if u.y <= lim:
            lo.x, lo.z = min(lo.x, u.x), min(lo.z, u.z)
            hi.x, hi.z = max(hi.x, u.x), max(hi.z, u.z)
    if lo.x > hi.x:
        return (mn.x + mx.x) * 0.5, (mn.z + mx.z) * 0.5
    return (lo.x + hi.x) * 0.5, (lo.z + hi.z) * 0.5


def unity_points(ob):
    mw = ob.matrix_world
    return [b2u(mw @ v.co) for v in ob.data.vertices]


def auto_perches(pts, n=3):
    """Chỗ chim đậu: n điểm trên mặt ngoài tán (cao 55–85% cây, trong khoảng 1–3.6 m), chia đều quanh thân, lùi vào 8% cho chim
    đứng trên lá chứ không lơ lửng. Gốc cây đã ở (0, 0, 0)."""
    h = max(p.y for p in pts)
    lo, hi = max(1.0, 0.55 * h), min(3.6, 0.85 * h)
    if lo > hi:
        lo, hi = 0.5 * h, 0.9 * h
    best, bestd = [None] * n, [-1.0] * n
    for p in pts:
        if not (lo <= p.y <= hi):
            continue
        d = math.hypot(p.x, p.z)
        a = (math.atan2(p.z, p.x) + 2.0 * math.pi) % (2.0 * math.pi)
        k = int(a / (2.0 * math.pi / n)) % n
        if d > bestd[k]:
            bestd[k], best[k] = d, p
    return [Vector((b.x * 0.92, b.y, b.z * 0.92)) for b in best if b is not None]


def front_x(ob, pts, y, z, fallback):
    """Mặt trước của nhà (x Unity) ở độ cao y, chỗ z: bắn tia từ phía +X vào (đúng cả với nhà ít đỉnh); trượt thì lấy đỉnh gần đó."""
    origin = u2b(Vector((fallback + 2.0, y, z)))
    hit, loc, _n, _i = ob.ray_cast(origin, u2b(Vector((-1.0, 0.0, 0.0))))   # lưới đã ở gốc thế giới (ma trận đơn vị)
    if hit:
        return b2u(loc).x
    xs = [p.x for p in pts if abs(p.y - y) < 0.3 and abs(p.z - z) < 0.35]
    return max(xs) if xs else fallback


def auto_house_anchors(ob, pts):
    """Mốc nhà (cửa nhìn +X Unity): đèn lồng treo cách mặt trước 16 cm ở cao 1.5 m (như nhà bản code), bậc cửa, đỉnh ống khói."""
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    h = mx.y - mn.y
    lamp_y = min(1.52, 0.55 * h)
    lamp_z = max(mn.z + 0.25, min(mx.z - 0.25, -1.0))
    cz = (mn.z + mx.z) * 0.5
    top = max(pts, key=lambda p: p.y)
    return {
        "Anchor_Lamp": Vector((front_x(ob, pts, lamp_y, lamp_z, mx.x) + 0.16, lamp_y, lamp_z)),
        "Anchor_Door": Vector((front_x(ob, pts, 0.4, cz, mx.x) + 0.4, 0.0, cz)),
        "Anchor_Chimney": Vector((top.x, top.y, top.z)),
    }


def mode_fit(src, slot, out, catalog, turn, front, up_z, decimate, keep_size):
    """Model ngoài → đúng chuẩn ô: gộp lưới, dựng đứng (--up z), xoay (--turn / --front), co về cỡ chuẩn, đặt gốc, giảm tam giác,
    giữ / tự đặt mốc (Anchor_* nhà, Perch_* cây), xuất FBX nhúng texture."""
    cat = load_catalog(catalog)
    info = cat.get(slot) if cat else None
    if info is None:
        raise SystemExit("Không thấy ô " + slot + " trong " + str(catalog))
    kind = info["kind"]
    clear()
    new = import_any(src)
    meshes = [o for o in new if o.type == 'MESH']
    if not meshes:
        raise SystemExit("File không có lưới")
    marks = {}   # mốc có sẵn trong file (Anchor_* / Perch_*): giữ, đi theo phép biến đổi của model
    for o in new:
        base = o.name.split(".")[0]
        if o.type == 'EMPTY' and (base.startswith("Anchor_") or base.startswith("Perch")):
            marks[base] = o.matrix_world.translation.copy()
    for o in new:   # bỏ xương / đèn / camera đi kèm (cảnh vật đứng yên)
        if o.type not in ('MESH', 'EMPTY'):
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.make_single_user(object=True, obdata=True)   # lưới dùng chung (glTF hay có) thì không "apply" được
    for o in meshes:   # gỡ cha (empty gốc của glTF) nhưng giữ chỗ
        if o.parent is not None:
            mw = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = mw
    for o in meshes:
        for md in list(o.modifiers):   # xương đã bỏ: modifier Armature thừa
            if md.type == 'ARMATURE':
                o.modifiers.remove(md)
    if len(meshes) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    for o in list(bpy.data.objects):
        if o.type == 'EMPTY':
            bpy.data.objects.remove(o, do_unlink=True)
    ob.name = slot
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    acc = Matrix.Identity(4)   # mọi phép biến đổi lưới, áp lại cho mốc

    def apply(m):
        nonlocal acc
        ob.data.transform(m)
        ob.data.update()
        acc = m @ acc

    if up_z:   # file dựng trục Z lên mà trình nạp tưởng Y lên → model nằm: dựng lại
        apply(Matrix.Rotation(math.radians(-90.0), 4, 'X'))
    if kind == "House" and not turn and not front:
        front = "front"
        print("Nhà: coi như cửa nhìn ra phía trước (Front view của tool, +Z glTF) → xoay -90° cho cửa nhìn +X như game. "
              "Sai thì thêm --front left|right|back hoặc --turn <độ>.")
    if front:
        turn = (turn or 0.0) + FRONT_TURN[front]
    if turn:
        apply(Matrix.Rotation(math.radians(turn), 4, 'Z'))
    mn, mx = bounds_unity([ob])
    size = mx - mn
    std = Vector(info["size"])
    smin = Vector(info["min"])
    smax = Vector(info["max"])
    if kind == "FenceRails" and size.z > size.x:
        apply(Matrix.Rotation(math.radians(90), 4, 'Z'))   # thanh rào phải chạy dọc X (Unity) = -X (Blender)
        mn, mx = bounds_unity([ob])
        size = mx - mn
    if std.y > 1.2 * max(std.x, std.z) and size.y < 0.7 * max(size.x, size.z):
        print("CẢNH BÁO: ô này đứng cao mà model đang nằm (cao %.2f, ngang %.2f) — thử thêm --up z" % (size.y, max(size.x, size.z)))
    k = 1.0
    if not keep_size:
        if std.y > 0.02:
            k = std.y / max(size.y, 1e-4)   # theo bề cao chuẩn
        else:
            k = max(std.x, std.z) / max(size.x, size.z, 1e-4)   # món dẹt (lá súng): theo bề ngang
    # gốc: giữa khung chuẩn theo ngang, đáy = đáy chuẩn (đá chìm, cột chôn...) — tính sau khi co
    cx, cz = (mn.x + mx.x) * 0.5 * k, (mn.z + mx.z) * 0.5 * k
    tx, tz = (smin.x + smax.x) * 0.5, (smin.z + smax.z) * 0.5
    if kind in ROOTED:   # gốc = chân thân / chân cột (tán lệch không kéo thân ra khỏi chỗ đứng)
        bx, bz = base_center(ob, mn, mx)
        cx, cz, tx, tz = bx * k, bz * k, 0.0, 0.0
    if kind == "FenceRails":   # thanh rào: đầu trái chạm cột đầu như khuôn
        cx, tx = mn.x * k, smin.x
    ty = smin.y * (k * size.y / std.y if std.y > 0.02 else 1.0)
    move_u = Vector((tx - cx, ty - mn.y * k, tz - cz))
    apply(Matrix.Translation(u2b(move_u)) @ Matrix.Scale(k, 4))
    tris = tri_count([ob])
    budget = info["budget"]
    if decimate and tris > budget:
        mod = ob.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = max(0.01, budget * 0.95 / tris)
        bpy.ops.object.modifier_apply(modifier=mod.name)
        print("Giảm tam giác: %d → %d (ngân sách %d)" % (tris, tri_count([ob]), budget))
    pts = unity_points(ob)
    marks = {n: b2u(acc @ p) for n, p in marks.items()}
    made = []
    if kind == "House" and not any(n.startswith("Anchor_") for n in marks):
        marks.update(auto_house_anchors(ob, pts))
        made.append("Anchor_Lamp / Door / Chimney")
    if kind == "Tree" and not any(n.startswith("Perch") for n in marks):
        for i, p in enumerate(auto_perches(pts)):
            marks["Perch_%d" % (i + 1)] = p
        made.append("Perch_1..%d" % sum(1 for n in marks if n.startswith("Perch")))
    empties = [make_empty(n, u2b(p), ob, 0.1) for n, p in sorted(marks.items())]
    for n, p in sorted(marks.items()):
        print("  mốc %-15s (%.2f, %.2f, %.2f)%s" % (n, p.x, p.y, p.z, "  ← tự đặt" if made else ""))
    report(slot, [ob], info)
    export_fbx(out, [ob] + empties, embed=True)
    print("FIT_OK", out)


def mode_export(slot, out, catalog):
    cat = load_catalog(catalog)
    info = cat.get(slot) if cat else None
    objs = [o for o in bpy.context.scene.objects if o.type in ('MESH', 'EMPTY') and (o.select_get() or not any(x.select_get() for x in bpy.context.scene.objects))]
    if not any(o.type == 'MESH' for o in objs):
        raise SystemExit("Cảnh không có lưới để xuất")
    report(slot, objs, info)
    export_fbx(out, objs, embed=True)
    print("EXPORT_OK", out)


def main():
    if not ARGS:
        print(__doc__)
        return
    cmd = ARGS[0]
    if cmd == "templates":
        ok = mode_templates(ARGS[1], ARGS[2], ARGS[3] if len(ARGS) > 3 else None)
        sys.exit(0 if ok else 1)
    flags = [a for a in ARGS if a.startswith("--")]
    pos = [a for a in ARGS if not a.startswith("--")]
    def opt(name):
        if name not in ARGS:
            return None
        i = ARGS.index(name)
        pos.remove(ARGS[i + 1])
        return ARGS[i + 1]

    turn = float(opt("--turn") or 0.0)
    front = opt("--front")
    if front is not None and front not in FRONT_TURN:
        raise SystemExit("--front phải là một trong: " + ", ".join(FRONT_TURN))
    up = (opt("--up") or "y").lower()
    if cmd == "fit":
        mode_fit(pos[1], pos[2], pos[3], pos[4] if len(pos) > 4 else None, turn, front, up == "z",
                 "--no-decimate" not in flags, "--keep-size" in flags)
    elif cmd == "export":
        mode_export(pos[1], pos[2], pos[3] if len(pos) > 3 else None)
    else:
        print(__doc__)


main()
