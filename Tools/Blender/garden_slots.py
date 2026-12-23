# -*- coding: utf-8 -*-
"""
garden_slots.py — Khuôn FBX cho 34 ô model cảnh vật vườn (Phase 21.6) + đưa model của bạn (tool AI, tự làm) về đúng chuẩn game.
Chuẩn từng ô: Docs/GARDEN_SPEC.md. Đứng ở gốc repo:

1) Dựng khuôn (đúng lưới bản code: cỡ, gốc, trục, mốc nhà, chỗ chim đậu) + kiểm lại FBX + ảnh xem trước từng ô:
    dotnet run --project Tools/GardenPreview -c Release -- --slots out/garden_slots
    blender -b --factory-startup -P Tools/Blender/garden_slots.py -- templates out/garden_slots Tools/Blender/garden_templates [out/garden_slots_png]
    python3 Tools/Blender/garden_sheet.py out/garden_slots out/garden_slots_png Docs/art/16_phase21_khuon_canh_vat.jpg

2) Đưa 1 model về chuẩn của ô (GLB / glTF / FBX / OBJ từ tool AI): xoay đứng, co về cỡ chuẩn, đặt gốc đúng chỗ, giảm tam giác
   cho vừa ngân sách, xuất FBX đúng thiết lập — thả thẳng vào Assets/PawAI/Resources/Garden/Models/:
    blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit cay_soi.glb Tree_Oak out/Tree_Oak.fbx Tools/Blender/garden_templates/slots.json
        [--front front|back|left|right] [--turn 90] [--up z] [--no-decimate] [--keep-size] [--bake | --no-bake] [--tex 1024] [--tex-dir <dir>]
        [--split <kiểu>:<Tên>:...[;<kiểu 2>...]]   (tách phần chuyển động, xem split_parts)
   --front: mặt trước (cửa nhà) của model khi xem ở góc chính diện (Front) của tool; nhà mặc định "front" (đa số tool AI) → cửa nhìn +X.
   --up z : file dựng trục Z lên (model nạp vào bị nằm). Mốc Anchor_* / Perch_* có sẵn trong file được giữ; nhà / cây thiếu mốc
            thì script tự đặt (đèn lồng, bậc cửa, ống khói / 3 chỗ chim đậu). Texture được nhúng trong FBX.
   --bake : gộp đỉnh rồi mới giảm, mở UV mới, chuyển màu ảnh gốc sang ảnh mới --tex px (JPEG). Tự bật khi model có ảnh texture và phải
            giảm > 2 lần (Hunyuan3D / Meshy chưa Simplify: 40.000 → 5.000 tam giác; giảm thẳng thì lưới rách dọc mép UV thành mảnh nhọn).
            --no-bake để tắt.
   FBX ra trong .../Resources/...: ảnh màu nhúng trong FBX được chép luôn ra Resources/ModelTextures/<TênFile>_Albedo.jpg — game
   gắn ảnh này khi Unity không gắn ảnh nhúng (thiếu file này thì model hiện xám trơn trên máy, như bản Android 17/12).
   FBX ra chỗ khác (out/...): nhớ chép tay ảnh đó (hoặc --tex-dir <thư mục ModelTextures>).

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
import tempfile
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


def keep_normal(nt, *shaders):
    """Cycles lật pháp tuyến ở mặt sau tam giác; shader lá / cỏ của game thì không (thẻ lá 2 mặt dùng chung pháp tuyến tán) → lật trả lại."""
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    neg = nt.nodes.new("ShaderNodeVectorMath")
    neg.operation = 'SCALE'
    neg.inputs["Scale"].default_value = -1.0
    nt.links.new(geo.outputs["Normal"], neg.inputs[0])
    keep = nt.nodes.new("ShaderNodeMix")
    keep.data_type = 'VECTOR'
    nt.links.new(geo.outputs["Backfacing"], keep.inputs[0])
    nt.links.new(geo.outputs["Normal"], keep.inputs[4])
    nt.links.new(neg.outputs[0], keep.inputs[5])
    for sh in shaders:
        nt.links.new(keep.outputs[1], sh.inputs["Normal"])


def material(kind, leaf_img, preview=False):
    """Vật liệu khuôn: tên PawAI_<loại> (game đổi sang vật liệu của vườn khi nạp), trong Blender xem gần giống game.
    preview=True (chỉ để render ảnh): lá cho ánh sáng xuyên qua như shader lá 2 mặt của game, khỏi đen mặt sau."""
    name = "PawAI_" + kind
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
        tint = nt.nodes.new("ShaderNodeMix")   # màu đỉnh của lá là hệ số nhuộm: 0,5 = giữ nguyên màu ảnh (như shader game: ảnh × màu đỉnh × 2)
        tint.data_type = 'RGBA'
        tint.blend_type = 'MULTIPLY'
        tint.inputs[0].default_value = 1.0
        tint.inputs[7].default_value = (2.0, 2.0, 2.0, 1.0)
        nt.links.new(mix.outputs[2], tint.inputs[6])
        mix = tint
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
            keep_normal(nt, bsdf, tr)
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
        if kind == "Grass" and preview:
            keep_normal(nt, bsdf)
        if kind == "Glow":
            nt.links.new(col.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = 1.2
    return m


LEAF = "FoliageAtlas.png"   # ảnh lá của game (Resources/Garden/Textures), khuôn dùng bản thu nhỏ 1024 px


def small_leaf(src, dst, px=1024):
    """Chép ảnh lá thu nhỏ vào thư mục khuôn (bản 2048 px của game nặng 4 MB, khuôn chỉ cần thấy hình lá)."""
    img = bpy.data.images.load(src)
    img.scale(px, px)
    img.filepath_raw = dst
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


def load_leaf(folder):
    path = os.path.join(folder, LEAF)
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
    False: chỉ ghi tên ảnh, không đường dẫn máy dựng (khuôn: FoliageAtlas.png nằm cạnh FBX)."""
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


def embedded_images(path):
    """Ảnh JPEG / PNG nhúng trong FBX nhị phân (thuộc tính Content kiểu 'R': 1 byte 'R' + độ dài uint32 rồi tới dữ liệu ảnh)."""
    import struct
    b = open(path, 'rb').read()
    out = []
    for sig in (b'\xff\xd8\xff', b'\x89PNG\r\n\x1a\n'):
        i = 0
        while True:
            i = b.find(sig, i)
            if i < 0:
                break
            if i >= 5 and b[i - 5:i - 4] == b'R':
                n = struct.unpack('<I', b[i - 4:i])[0]
                out.append(b[i:i + n])
                i += n
            else:
                i += 1
    return out


def model_texture_dir(fbx_path):
    """Thư mục Resources/ModelTextures của FBX nằm trong .../Resources/... (None nếu FBX ra chỗ khác)."""
    p = os.path.abspath(fbx_path).replace('\\', '/')
    k = p.rfind('/Resources/')
    return p[:k] + '/Resources/ModelTextures' if k >= 0 else None


def copy_model_texture(fbx_path, tex_dir=None):
    """Chép ảnh màu nhúng trong FBX ra <ModelTextures>/<TênFile>_Albedo.jpg|png đúng từng byte (game: ModelTextures.Fill).
    Unity không phải lúc nào cũng gắn ảnh nhúng vào vật liệu: thiếu bản riêng này model hiện xám trơn."""
    tex_dir = tex_dir or model_texture_dir(fbx_path)
    imgs = embedded_images(fbx_path)
    if not imgs:
        print("CHÚ Ý: FBX không có ảnh nhúng, game sẽ không có ảnh màu cho model này")
        return None
    if tex_dir is None:
        print("CHÚ Ý: nhớ chép ảnh màu ra Resources/ModelTextures/%s_Albedo.jpg (hoặc chạy lại với --tex-dir)" %
              os.path.splitext(os.path.basename(fbx_path))[0])
        return None
    img = imgs[0]
    ext = '.jpg' if img[:3] == b'\xff\xd8\xff' else '.png'
    name = os.path.splitext(os.path.basename(fbx_path))[0]
    os.makedirs(tex_dir, exist_ok=True)
    for old in ('.jpg', '.png'):
        q = os.path.join(tex_dir, name + '_Albedo' + old)
        if old != ext and os.path.exists(q):
            os.remove(q)
    dst = os.path.join(tex_dir, name + '_Albedo' + ext)
    with open(dst, 'wb') as f:
        f.write(img)
    print("Ảnh màu riêng:", dst, "(%d KB)" % (len(img) // 1024))
    return dst


def names_only():
    """Bộ xuất FBX của Blender luôn ghi thêm đường dẫn tuyệt đối của ảnh (thư mục máy dựng khuôn): chỉ giữ tên file, để FBX khuôn
    đưa sang máy khác vẫn tìm ảnh cạnh nó (Unity / Blender đọc RelativeFilename)."""
    try:
        import io_scene_fbx.export_fbx_bin as fbx_bin
    except ImportError:
        return
    orig = getattr(fbx_bin, "_gen_vid_path", None)
    if orig is None or getattr(orig, "_pawai", False):
        return

    def rel(img, scene_data):
        _abs, r = orig(img, scene_data)
        return r, r

    rel._pawai = True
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
    if "PawAI_Foliage" in mats and not any(im.name.startswith("FoliageAtlas") and im.has_data for im in bpy.data.images):
        missing.append("ảnh %s cạnh FBX" % LEAF)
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
    # ảnh lá (FBX khuôn trỏ tới, mở Blender thấy lá) + bảng ô (cho chế độ fit / export)
    if os.path.exists(os.path.join(src, LEAF)):
        small_leaf(os.path.join(src, LEAF), os.path.join(out_dir, LEAF))
    if os.path.exists(os.path.join(src, "slots.json")):
        shutil.copyfile(os.path.join(src, "slots.json"), os.path.join(out_dir, "slots.json"))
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


TREE_WIDE_MAX = 1.2   # cây: tán rộng nhất 1,2 × tán cây code của ô (giữ khoảng cách giữa các cây như bản code)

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


def first_image(ob):
    """Ảnh màu chính của lưới (ảnh nối vào Base Color của vật liệu đầu tiên có ảnh), None nếu không có."""
    for m in ob.data.materials:
        if m is None or not m.use_nodes:
            continue
        for n in m.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED':
                for l in n.inputs["Base Color"].links:
                    if l.from_node.type == 'TEX_IMAGE' and l.from_node.image is not None:
                        return l.from_node.image
    return None


def _image_array(img):
    """Ảnh Blender → mảng numpy (cao, rộng, 3) float 0..1, hàng 0 ở dưới (như UV)."""
    import numpy as np
    if not img.has_data:
        _ = img.pixels[0]   # ảnh nhét trong GLB chưa giải nén: đọc 1 điểm để Blender nạp (không thì foreach_get ra toàn 0)
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    return px.reshape(h, w, 4)[:, :, :3]


def _sample(tex, uv):
    """Lấy màu song tuyến tại các UV (N, 2), lặp (repeat) như GPU."""
    import numpy as np
    h, w, _ = tex.shape
    x = (uv[:, 0] % 1.0) * w - 0.5
    y = (uv[:, 1] % 1.0) * h - 0.5
    x0 = np.floor(x).astype(np.int64)
    y0 = np.floor(y).astype(np.int64)
    fx = (x - x0)[:, None]
    fy = (y - y0)[:, None]
    x0m, x1m = x0 % w, (x0 + 1) % w
    y0m, y1m = y0 % h, (y0 + 1) % h
    return (tex[y0m, x0m] * (1 - fx) * (1 - fy) + tex[y0m, x1m] * fx * (1 - fy) +
            tex[y1m, x0m] * (1 - fx) * fy + tex[y1m, x1m] * fx * fy)


def _dilate(col, mask, steps):
    """Loang màu ra ô trống quanh đảo UV (khỏi viền đen khi mipmap / lọc ảnh)."""
    import numpy as np
    col = col.copy()
    mask = mask.copy()
    for _ in range(steps):
        acc = np.zeros_like(col)
        cnt = np.zeros(mask.shape, dtype=np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            m = np.roll(np.roll(mask, dy, 0), dx, 1)
            c = np.roll(np.roll(col, dy, 0), dx, 1)
            acc += c * m[:, :, None]
            cnt += m
        grow = (~mask) & (cnt > 0)
        if not grow.any():
            break
        col[grow] = acc[grow] / cnt[grow][:, None]
        mask = mask | grow
    if (~mask).any():
        col[~mask] = col[mask].mean(axis=0)
    return col


def bake_decimate(ob, slot, target_tris, tex_px, work_dir):
    """Giảm tam giác + chuyển texture sang lưới mới, cho model AI chưa Simplify (Hunyuan3D / Meshy ~40.000 tam giác):
    1) gộp đỉnh trùng (tool AI tách đỉnh dọc mép UV; giảm thẳng thì lưới rách thành mảnh nhọn), 2) giảm tam giác, 3) mở UV mới
    (Smart UV), 4) mỗi ô ảnh mới tìm điểm gần nhất trên bản gốc, lấy màu ảnh gốc tại UV gốc ở đó (chỉ màu: bỏ kim loại / độ nhám).
    Bước 4 làm bằng numpy + BVH thay cho "Bake" của Cycles (Blender 4.0 Ubuntu chạy không GPU nướng ra ảnh đen).
    Trả về lưới mới (bản gốc bị xóa). Ảnh lưu JPEG <work_dir>/<slot>_Albedo.jpg (thư mục tạm) để FBX nhúng; vật liệu tên <slot>_Mat
    (không phải PawAI_*: game giữ ảnh riêng)."""
    import numpy as np
    import bmesh
    from mathutils.bvhtree import BVHTree
    scn = bpy.context.scene
    hi = ob
    src_img = first_image(hi)
    if src_img is None:
        raise SystemExit("Không thấy ảnh màu (Base Color) để chuyển")
    tex = _image_array(src_img)
    # bản gốc: tam giác + UV gốc cho tra cứu
    bm_hi = bmesh.new()
    bm_hi.from_mesh(hi.data)
    bmesh.ops.triangulate(bm_hi, faces=bm_hi.faces[:])
    bm_hi.faces.ensure_lookup_table()
    uvl = bm_hi.loops.layers.uv.active
    tri_pos = np.array([[l.vert.co[:] for l in f.loops] for f in bm_hi.faces], dtype=np.float64)
    tri_uv = np.array([[l[uvl].uv[:] for l in f.loops] for f in bm_hi.faces], dtype=np.float64)
    bvh = BVHTree.FromBMesh(bm_hi)
    tris = len(bm_hi.faces)
    # bản giảm
    lo = hi.copy()
    lo.data = hi.data.copy()
    scn.collection.objects.link(lo)
    hi.name = slot + "_src"
    lo.name = slot
    bpy.ops.object.select_all(action='DESELECT')
    lo.select_set(True)
    bpy.context.view_layer.objects.active = lo
    mn, mx = bounds_unity([hi])
    size = max((mx - mn).x, (mx - mn).y, (mx - mn).z)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=size * 1e-5)
    bpy.ops.object.mode_set(mode='OBJECT')
    me = lo.data
    while me.uv_layers:   # bỏ UV cũ trước khi giảm: bộ giảm giữ nguyên mép UV (lưới kẹt ở ~8.000 tam giác, méo hình)
        me.uv_layers.remove(me.uv_layers[0])
    for a in [a.name for a in me.color_attributes]:
        me.color_attributes.remove(me.color_attributes[a])
    mod = lo.modifiers.new("Decimate", 'DECIMATE')
    mod.ratio = max(0.01, target_tris / max(tri_count([lo]), 1))
    bpy.ops.object.modifier_apply(modifier=mod.name)
    how = "gộp đỉnh"
    if tri_count([lo]) > target_tris * 1.1:
        # lưới nhiều lỗ / ống mảnh (cây Hunyuan): bộ giảm kẹt ~8.000 tam giác và co méo → dựng lại bề mặt bằng voxel (giữ hình,
        # lưới sạch) rồi mới giảm. Voxel = 1/160 cạnh dài nhất (cây 5 m: ~3 cm)
        stuck = tri_count([lo])
        lo.data = hi.data.copy()
        me = lo.data
        while me.uv_layers:
            me.uv_layers.remove(me.uv_layers[0])
        rm = lo.modifiers.new("Remesh", 'REMESH')
        rm.mode = 'VOXEL'
        rm.voxel_size = size / 160.0
        rm.adaptivity = 0.0
        bpy.ops.object.modifier_apply(modifier=rm.name)
        mod = lo.modifiers.new("Decimate", 'DECIMATE')
        mod.ratio = max(0.001, target_tris / max(tri_count([lo]), 1))
        bpy.ops.object.modifier_apply(modifier=mod.name)
        how = "voxel (giảm thẳng kẹt ở %d)" % stuck
    me.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(85.0), island_margin=0.0015, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    try:   # xếp lại đảo UV khít hơn (Smart UV để trống nhiều): ảnh 1024 dùng được nhiều ô hơn
        bpy.ops.uv.pack_islands(margin=0.0015, rotate=True, shape_method='CONCAVE')
    except TypeError:
        bpy.ops.uv.pack_islands(margin=0.0015, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')
    # quét ảnh mới: ô ảnh thuộc tam giác nào (trọng tâm UV), điểm 3D tương ứng
    R = tex_px
    bm_lo = bmesh.new()
    bm_lo.from_mesh(me)
    bmesh.ops.triangulate(bm_lo, faces=bm_lo.faces[:])
    luv = bm_lo.loops.layers.uv.active
    pts, idx = [], []
    for f in bm_lo.faces:
        uv = np.array([l[luv].uv[:] for l in f.loops]) * R - 0.5
        p = np.array([l.vert.co[:] for l in f.loops])
        x0, y0 = np.floor(uv.min(axis=0) - 1).astype(int)
        x1, y1 = np.ceil(uv.max(axis=0) + 1).astype(int)
        xs, ys = np.meshgrid(np.arange(max(x0, 0), min(x1, R - 1) + 1), np.arange(max(y0, 0), min(y1, R - 1) + 1))
        q = np.stack([xs.ravel(), ys.ravel()], axis=1).astype(np.float64)
        a, b, c = uv
        v0, v1 = b - a, c - a
        d = v0[0] * v1[1] - v1[0] * v0[1]
        if abs(d) < 1e-12:
            continue
        w1 = ((q[:, 0] - a[0]) * v1[1] - v1[0] * (q[:, 1] - a[1])) / d
        w2 = (v0[0] * (q[:, 1] - a[1]) - (q[:, 0] - a[0]) * v0[1]) / d
        w0 = 1 - w1 - w2
        e = -0.6 / max(1.0, math.sqrt(abs(d)))   # nới 0,6 ô: phủ kín mép tam giác
        ok = (w0 >= e) & (w1 >= e) & (w2 >= e)
        if not ok.any():
            continue
        W = np.clip(np.stack([w0[ok], w1[ok], w2[ok]], axis=1), 0, None)
        W /= W.sum(axis=1, keepdims=True)
        pts.append(W @ p)
        idx.append(q[ok].astype(np.int64))
    pts = np.concatenate(pts)
    idx = np.concatenate(idx)
    col = np.zeros((R, R, 3), dtype=np.float32)
    mask = np.zeros((R, R), dtype=bool)
    from mathutils import Vector as V
    out_uv = np.zeros((len(pts), 2))
    good = np.zeros(len(pts), dtype=bool)
    for i, pt in enumerate(pts):
        loc, _n, fi, _d = bvh.find_nearest(V(pt))
        if fi is None:
            continue
        t = tri_pos[fi]
        v0, v1, v2 = t[1] - t[0], t[2] - t[0], np.array(loc) - t[0]
        d00, d01, d11 = v0 @ v0, v0 @ v1, v1 @ v1
        d20, d21 = v2 @ v0, v2 @ v1
        den = d00 * d11 - d01 * d01
        if den <= 1e-20:
            out_uv[i] = tri_uv[fi][0]
        else:
            bv = (d11 * d20 - d01 * d21) / den
            bw = (d00 * d21 - d01 * d20) / den
            out_uv[i] = tri_uv[fi][0] * (1 - bv - bw) + tri_uv[fi][1] * bv + tri_uv[fi][2] * bw
        good[i] = True
    c = _sample(tex, out_uv[good])
    ii = idx[good]
    col[ii[:, 1], ii[:, 0]] = c
    mask[ii[:, 1], ii[:, 0]] = True
    cover = mask.mean()
    col = _dilate(col, mask, 8)
    bm_hi.free()
    bm_lo.free()
    img = bpy.data.images.new(slot + "_Albedo", R, R, alpha=False)
    rgba = np.concatenate([col, np.ones((R, R, 1), dtype=np.float32)], axis=2)
    img.pixels.foreach_set(rgba.ravel())
    os.makedirs(work_dir, exist_ok=True)
    path = os.path.join(work_dir, slot + "_Albedo.jpg")
    img.filepath_raw = path
    img.file_format = 'JPEG'
    scn.render.image_settings.quality = 90
    img.save()
    img.filepath = path
    img.reload()
    mat = bpy.data.materials.new(slot + "_Mat")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = 0.85
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = img
    nt.links.new(tn.outputs["Color"], bsdf.inputs["Base Color"])
    me.materials.clear()
    me.materials.append(mat)
    for p in me.polygons:
        p.use_smooth = False
    bpy.data.objects.remove(hi, do_unlink=True)
    print("Chuyển texture: %d tam giác → %d (%s), ảnh %d px phủ %.0f%%, %d điểm → %s"
          % (tris, tri_count([lo]), how, R, cover * 100, int(good.sum()), path))
    return lo


def split_parts(ob, spec):
    """Tách lưới đã fit thành phần đặt tên (game ẩn / di chuyển từng phần). spec (tọa độ Unity, gốc ở tâm ngang của món):
      height:Bite:6          N lớp theo bề cao, Bite_0 dưới cùng
      axis:Bite:5 | axis-:Bite:5   N khúc dọc trục X Unity, Bite_0 ở đầu −X (axis-: ở đầu +X)
      sector:Bite:4[:Core:0.22]   N múi quanh trục đứng (+ lõi bán kính < tỉ lệ × bán kính món)
      cluster:Bite:3         N cụm (k-means tâm mặt)
      gmm:Bite:2             N khối dẹt chồng nhau (hỗn hợp Gauss), thấp trước
      pca:Bite               2 khối cắt theo trục chính tại chỗ thưa mặt nhất, thấp trước
      islands:Bite:2         N mảnh lưới rời lớn nhất (mảnh vụn nhập mảnh gần nhất), thấp trước
      top:Lid:0.78[:Box]     mặt cao hơn tỉ lệ × bề cao → Lid, còn lại Box (không có tên 4 thì phần còn lại giữ tên ô)
      inner:Milk:0.72:0.45   mặt trong bán kính < tỉ lệ × R, hướng lên, cao hơn tỉ lệ 2 × bề cao → Milk
      color:Flag:r>0.45,g<0.3,b<0.3   mặt có màu ảnh tại tâm UV thỏa điều kiện → Flag (kênh r g b, s = độ rực max − min)
      color:Lantern#:s>0.3:3  như trên, chia thành 3 phần theo trục X (# = số thứ tự, không có # thì Tên_0..)
    Phần còn lại (không thuộc phần nào) giữ tên ô. Trả về danh sách object."""
    import bmesh
    import numpy as np
    bits = spec.split(":")
    mode, name = bits[0], bits[1]

    def nm(i):   # "Lantern#" → Lantern0..; "Bite" → Bite_0..
        return name.replace("#", str(i)) if "#" in name else "%s_%d" % (name, i)
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    cen = np.array([tuple(b2u(f.calc_center_median())) for f in bm.faces])
    nrm = np.array([tuple(b2u(f.normal)) for f in bm.faces])
    mn, mx = cen.min(axis=0), cen.max(axis=0)
    c = (mn + mx) * 0.5
    H = max(mx[1] - mn[1], 1e-5)
    lab = np.full(len(cen), -1)
    names = []
    if mode == "height":
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        t = (cen[:, 1] - mn[1]) / H
        lab = np.minimum((t * n).astype(int), n - 1)
    elif mode in ("axis", "axis-"):
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        t = (cen[:, 0] - mn[0]) / max(mx[0] - mn[0], 1e-5)
        if mode == "axis-":
            t = 1.0 - t
        lab = np.minimum((t * n).astype(int), n - 1)
    elif mode == "sector":
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        d = cen[:, [0, 2]] - c[[0, 2]]
        a = (np.arctan2(d[:, 1], d[:, 0]) + 2 * np.pi) % (2 * np.pi)
        # xoay để mép múi rơi vào khe thưa mặt nhất (khe giữa các miếng)
        hist, edges = np.histogram(a, bins=72, range=(0, 2 * np.pi))
        best, off = None, 0.0
        for k in range(72 // n):
            o = edges[k]
            score = sum(hist[(k + j * 72 // n) % 72] for j in range(n))
            if best is None or score < best:
                best, off = score, o
        lab = (((a - off) % (2 * np.pi)) / (2 * np.pi) * n).astype(int) % n
        if len(bits) > 4:
            R = np.sqrt((d ** 2).sum(axis=1))
            names.append(bits[3])
            lab[R < float(bits[4]) * R.max()] = n
    elif mode == "cluster":
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        rng = np.random.default_rng(3)
        pts = cen.copy()
        best = None
        for _ in range(8):
            cc = pts[rng.choice(len(pts), n, replace=False)]
            for _ in range(40):
                dd = ((pts[:, None, :] - cc[None]) ** 2).sum(axis=2)
                l = dd.argmin(axis=1)
                cc = np.array([pts[l == i].mean(axis=0) if (l == i).any() else cc[i] for i in range(n)])
            e = ((pts - cc[l]) ** 2).sum()
            if best is None or e < best[0]:
                best = (e, l, cc)
        lab = best[1]
        order = np.argsort(best[2][:, 1])   # thấp trước
        remap = np.empty(n, dtype=int)
        remap[order] = np.arange(n)
        lab = remap[lab]
    elif mode == "islands":   # n mảnh lưới rời lớn nhất (bánh xếp chồng...), mảnh vụn nhập vào mảnh gần nhất; thấp trước
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        parent = list(range(len(bm.verts)))

        def find(a):
            while parent[a] != a:
                parent[a] = parent[parent[a]]
                a = parent[a]
            return a
        bm.verts.ensure_lookup_table()
        for e in bm.edges:
            a, b = find(e.verts[0].index), find(e.verts[1].index)
            if a != b:
                parent[a] = b
        root = np.array([find(f.verts[0].index) for f in bm.faces])
        ids, cnt = np.unique(root, return_counts=True)
        big = ids[np.argsort(-cnt)[:n]]
        cc = np.array([cen[root == b].mean(axis=0) for b in big])
        order = np.argsort(cc[:, 1])
        isl = {}
        for r in ids:
            c0 = cen[root == r].mean(axis=0)
            isl[r] = int(((cc - c0) ** 2).sum(axis=1).argmin())
        lab = np.array([int(np.where(order == isl[r])[0][0]) for r in root])
        print("  %d mảnh rời, lấy %d mảnh lớn nhất (%s mặt)" % (len(ids), len(big), ", ".join(str(c) for c in sorted(cnt)[::-1][:n])))
    elif mode == "pca":   # 2 khối xếp lệch nhau (bánh chồng): cắt theo trục chính tại chỗ thưa mặt nhất (30–70% chiều dài); thấp trước
        names = [nm(0), nm(1)]
        q = cen - cen.mean(axis=0)
        ax = np.linalg.svd(q, full_matrices=False)[2][0]
        t = q @ ax
        lo, hi = t.min(), t.max()
        hist, edges = np.histogram(t, bins=40, range=(lo, hi))
        k = 12 + int(np.argmin(hist[12:28]))
        cut = (edges[k] + edges[k + 1]) * 0.5
        lab = (t > cut).astype(int)
        if cen[lab == 0, 1].mean() > cen[lab == 1, 1].mean():
            lab = 1 - lab
    elif mode == "gmm":   # n khối dẹt chồng lên nhau (bánh quy): hỗn hợp Gauss hiệp phương sai đầy đủ, tách đĩa nghiêng tốt hơn k-means; thấp trước
        n = int(bits[2])
        names = [nm(i) for i in range(n)]
        X = cen
        w = np.array([f.calc_area() for f in bm.faces]) + 1e-12
        best = None
        rng = np.random.default_rng(5)
        for trial in range(6):
            mu = X[rng.choice(len(X), n, replace=False)]
            cov = np.array([np.cov(X.T, aweights=w) for _ in range(n)])
            pi = np.full(n, 1.0 / n)
            for _ in range(80):
                ll = np.zeros((len(X), n))
                for i in range(n):
                    c = cov[i] + np.eye(3) * 1e-8
                    d = X - mu[i]
                    inv = np.linalg.inv(c)
                    ll[:, i] = np.log(pi[i]) - 0.5 * np.einsum("ij,jk,ik->i", d, inv, d) - 0.5 * np.log(np.linalg.det(c))
                m = ll.max(axis=1, keepdims=True)
                r = np.exp(ll - m)
                tot = (np.log(r.sum(axis=1)) + m[:, 0]) @ w
                r /= r.sum(axis=1, keepdims=True)
                rw = r * w[:, None]
                nk = rw.sum(axis=0) + 1e-12
                pi = nk / nk.sum()
                mu = (rw.T @ X) / nk[:, None]
                for i in range(n):
                    d = X - mu[i]
                    cov[i] = (rw[:, i, None] * d).T @ d / nk[i]
            if best is None or tot > best[0]:
                best = (tot, r.argmax(axis=1), mu)
        lab = best[1]
        order = np.argsort(best[2][:, 1])
        remap = np.empty(n, dtype=int)
        remap[order] = np.arange(n)
        lab = remap[lab]
    elif mode == "top":
        frac = float(bits[2])
        names = [name] + ([bits[3]] if len(bits) > 3 else [])
        lab = np.where(cen[:, 1] > mn[1] + frac * H, 0, 1 if len(bits) > 3 else -1)
    elif mode == "inner":
        frac, hfrac = float(bits[2]), float(bits[3])
        d = cen[:, [0, 2]] - c[[0, 2]]
        R = np.sqrt((d ** 2).sum(axis=1))
        names = [name]
        lab = np.where((R < frac * R.max()) & (nrm[:, 1] > 0.5) & (cen[:, 1] > mn[1] + hfrac * H), 0, -1)
    elif mode == "color":
        img = first_image(ob)
        tex = _image_array(img)
        uvl = bm.loops.layers.uv.active
        uv = np.array([tuple(sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops)) for f in bm.faces])
        col = _sample(tex, uv)[:, :3]
        col = np.concatenate([col, (col.max(axis=1) - col.min(axis=1))[:, None]], axis=1)   # kênh s = độ rực màu
        ok = np.ones(len(cen), dtype=bool)
        for cond in bits[2].split(","):
            ch = "rgbs".index(cond[0])
            v = float(cond[2:])
            ok &= (col[:, ch] > v) if cond[1] == ">" else (col[:, ch] < v)
        n = int(bits[3]) if len(bits) > 3 else 1   # color:Lantern#:s>0.3:3 → 3 phần xếp theo trục X (−X trước)
        names = [nm(i) for i in range(n)] if n > 1 else [name]
        lab = np.full(len(cen), -1)
        if n == 1:
            lab[ok] = 0
        elif ok.any():
            xs = cen[ok, 0]
            cc = np.quantile(xs, (np.arange(n) + 0.5) / n)
            for _ in range(30):
                l = np.abs(xs[:, None] - cc[None]).argmin(axis=1)
                cc = np.array([xs[l == i].mean() if (l == i).any() else cc[i] for i in range(n)])
            lab[np.where(ok)[0]] = l
    else:
        raise SystemExit("--split không hiểu: " + spec)
    bm.free()
    out = []
    groups = [(nm, i) for i, nm in enumerate(names)] + [(ob.name, -1)]
    for nm, i in groups:
        keep = lab == i
        if not keep.any():
            continue
        o = ob.copy()
        o.data = ob.data.copy()
        bpy.context.scene.collection.objects.link(o)
        b2 = bmesh.new()
        b2.from_mesh(o.data)
        b2.faces.ensure_lookup_table()
        dead = [f for f, k in zip(b2.faces, keep) if not k]
        bmesh.ops.delete(b2, geom=dead, context='FACES')
        b2.to_mesh(o.data)
        b2.free()
        o.name = nm
        o.data.name = nm
        # gốc phần = tâm khung của phần (game xoay / co / ẩn quanh tâm phần)
        vs = [v.co for v in o.data.vertices]
        lo = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
        hi = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
        mid = (lo + hi) * 0.5
        o.data.transform(Matrix.Translation(-mid))
        o.location = o.location + mid
        out.append((o, nm))
        print("  phần %-10s %6d mặt" % (nm, int(keep.sum())))
    bpy.data.objects.remove(ob, do_unlink=True)
    for o, nm in out:
        o.name = nm   # tên gốc đã trống sau khi xóa ob
        o.data.name = nm
    bpy.context.view_layer.update()   # matrix_world theo vị trí mới (khung bao / xuất file)
    return [o for o, _ in out]


def mode_fit(src, slot, out, catalog, turn, front, up_z, decimate, keep_size, bake=None, tex_px=1024, tex_dir=None, split=None):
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
        wide = max(size.x, size.z) * k
        if kind == "Tree" and wide > TREE_WIDE_MAX * max(std.x, std.z):
            # tán AI xòe rộng hơn cây code nhiều (sồi Hunyuan: 5,5 m so với 3,9 m): theo bề cao thì tán chạm cây bên cạnh → co theo bề ngang
            k2 = TREE_WIDE_MAX * max(std.x, std.z) / max(size.x, size.z)
            print("Cây: tán rộng %.2f m > %.1f × chuẩn %.2f m → co thêm (cao %.2f → %.2f m)"
                  % (wide, TREE_WIDE_MAX, max(std.x, std.z), size.y * k, size.y * k2))
            k = k2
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
    if bake is None:
        bake = first_image(ob) is not None and tris > budget * 2
    if decimate and tris > budget and bake:
        ob = bake_decimate(ob, slot, int(budget * 0.95), tex_px, tempfile.mkdtemp(prefix="pawai_bake_"))
    elif decimate and tris > budget:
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
    objs = [ob]
    if split:
        if empties:
            raise SystemExit("--split không dùng cho ô có mốc")
        objs = []
        for sp in split.split(";"):
            rest = [o for o in (objs or [ob]) if o.name == slot] if objs else [ob]
            if not rest:
                break
            done = [o for o in objs if o.name != slot]
            objs = done + split_parts(rest[0], sp)
    report(slot, objs, info)
    export_fbx(out, objs + empties, embed=True)
    copy_model_texture(out, tex_dir)
    print("FIT_OK", out)


def mode_export(slot, out, catalog, tex_dir=None):
    cat = load_catalog(catalog)
    info = cat.get(slot) if cat else None
    objs = [o for o in bpy.context.scene.objects if o.type in ('MESH', 'EMPTY') and (o.select_get() or not any(x.select_get() for x in bpy.context.scene.objects))]
    if not any(o.type == 'MESH' for o in objs):
        raise SystemExit("Cảnh không có lưới để xuất")
    report(slot, objs, info)
    export_fbx(out, objs, embed=True)
    copy_model_texture(out, tex_dir)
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
    tex = opt("--tex")
    tex_dir = opt("--tex-dir")
    split = opt("--split")
    if cmd == "fit":
        mode_fit(pos[1], pos[2], pos[3], pos[4] if len(pos) > 4 else None, turn, front, up == "z",
                 "--no-decimate" not in flags, "--keep-size" in flags,
                 True if "--bake" in flags else False if "--no-bake" in flags else None, int(tex or 1024), tex_dir, split)
    elif cmd == "export":
        mode_export(pos[1], pos[2], pos[3] if len(pos) > 3 else None, tex_dir)
    else:
        print(__doc__)


if __name__ == "__main__":
    main()
