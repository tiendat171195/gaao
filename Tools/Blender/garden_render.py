# -*- coding: utf-8 -*-
"""
garden_render.py — Dựng ảnh xem trước vườn Phase 21 từ đúng lưới game dựng lúc chạy (Tools/GardenPreview xuất PLY + PNG + scene.json).
Ảnh khác game ở shader (Cycles thay cho shader URP), còn hình dáng / màu / bố cục / độ cao / độ sâu là của code game.

    dotnet run --project Tools/GardenPreview -c Release -- <thư mục>
    blender -b -P Tools/Blender/garden_render.py -- <thư mục> <tên góc camera,...|all> <thư mục ảnh> [mẫu Cycles]

Tọa độ: Unity (x phải, y lên, z vào trong) -> Blender (x, y, z) = (-x, -z, y) như các script Phase 19–20.
"""

import bpy
import mathutils
import json
import math
import os
import sys
from mathutils import Vector, Matrix

CONV = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def u2b(v):
    return Vector((-v[0], -v[2], v[1]))


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def load_image(folder, name):
    path = os.path.join(folder, name + ".png")
    img = bpy.data.images.load(path)
    img.colorspace_settings.name = 'sRGB' if name == "LeafAtlas" else 'Non-Color'
    return img


def vcol(nt, name="Col"):
    n = nt.nodes.new("ShaderNodeVertexColor")
    n.layer_name = name
    return n


def world_xz_mapping(nt, scale):
    """Toạ độ thế giới Unity (x, z) / scale -> UV cho ảnh vân lặp liền (Blender: X = -x, Y = -z)."""
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (-1.0 / scale, -1.0 / scale, 1.0)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    return mp



def up_normal(nt, bsdf, k=0.75):
    """Giống shader game: lá cỏ / thẻ lá dùng pháp tuyến ngả lên trời (sáng đều 2 mặt, không lốm đốm mặt tối)."""
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    up = nt.nodes.new("ShaderNodeCombineXYZ")
    up.inputs["Z"].default_value = 1.0
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = 'VECTOR'
    mix.inputs[0].default_value = k
    nt.links.new(geo.outputs["Normal"], mix.inputs[4])
    nt.links.new(up.outputs["Vector"], mix.inputs[5])
    nrm = nt.nodes.new("ShaderNodeVectorMath"); nrm.operation = 'NORMALIZE'
    nt.links.new(mix.outputs[1], nrm.inputs[0])
    nt.links.new(nrm.outputs[0], bsdf.inputs["Normal"])

def mat_terrain(folder):
    m = bpy.data.materials.new("terrain")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = load_image(folder, "GroundDetail")
    mp = world_xz_mapping(nt, 1.6)
    nt.links.new(mp.outputs["Vector"], img.inputs["Vector"])
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(img.outputs["Color"], sep.inputs["Color"])
    uv = nt.nodes.new("ShaderNodeUVMap")
    suv = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(uv.outputs["UV"], suv.inputs[0])
    # chi tiết = cỏ * R + đá * B + (phần còn lại) * G
    m1 = nt.nodes.new("ShaderNodeMath"); m1.operation = 'MULTIPLY'
    nt.links.new(suv.outputs["X"], m1.inputs[0]); nt.links.new(sep.outputs["Red"], m1.inputs[1])
    m2 = nt.nodes.new("ShaderNodeMath"); m2.operation = 'MULTIPLY'
    nt.links.new(suv.outputs["Y"], m2.inputs[0]); nt.links.new(sep.outputs["Blue"], m2.inputs[1])
    rest = nt.nodes.new("ShaderNodeMath"); rest.operation = 'SUBTRACT'; rest.inputs[0].default_value = 1.0
    add0 = nt.nodes.new("ShaderNodeMath"); add0.operation = 'ADD'
    nt.links.new(suv.outputs["X"], add0.inputs[0]); nt.links.new(suv.outputs["Y"], add0.inputs[1])
    nt.links.new(add0.outputs[0], rest.inputs[1])
    clampr = nt.nodes.new("ShaderNodeClamp")
    nt.links.new(rest.outputs[0], clampr.inputs[0])
    m3 = nt.nodes.new("ShaderNodeMath"); m3.operation = 'MULTIPLY'
    nt.links.new(clampr.outputs[0], m3.inputs[0]); nt.links.new(sep.outputs["Green"], m3.inputs[1])
    s1 = nt.nodes.new("ShaderNodeMath"); s1.operation = 'ADD'
    nt.links.new(m1.outputs[0], s1.inputs[0]); nt.links.new(m2.outputs[0], s1.inputs[1])
    s2 = nt.nodes.new("ShaderNodeMath"); s2.operation = 'ADD'
    nt.links.new(s1.outputs[0], s2.inputs[0]); nt.links.new(m3.outputs[0], s2.inputs[1])
    # màu = màu đỉnh * (0,45 + 0,95 * chi tiết)
    k = nt.nodes.new("ShaderNodeMath"); k.operation = 'MULTIPLY_ADD'
    k.inputs[1].default_value = 0.95; k.inputs[2].default_value = 0.45
    nt.links.new(s2.outputs[0], k.inputs[0])
    mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'
    mul.inputs[0].default_value = 1.0
    nt.links.new(col.outputs["Color"], mul.inputs[6])
    nt.links.new(k.outputs[0], mul.inputs[7])
    nt.links.new(mul.outputs[2], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.92
    return m


def mat_solid(folder):
    m = bpy.data.materials.new("solid")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = load_image(folder, "SurfaceDetail")
    img.projection = 'BOX'
    img.projection_blend = 0.3
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (2.0, 2.0, 2.0)
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], img.inputs["Vector"])
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(img.outputs["Color"], sep.inputs["Color"])
    k = nt.nodes.new("ShaderNodeMath"); k.operation = 'MULTIPLY_ADD'
    k.inputs[1].default_value = 0.7; k.inputs[2].default_value = 0.58
    nt.links.new(sep.outputs["Red"], k.inputs[0])
    mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'
    mul.inputs[0].default_value = 1.0
    nt.links.new(col.outputs["Color"], mul.inputs[6])
    nt.links.new(k.outputs[0], mul.inputs[7])
    nt.links.new(mul.outputs[2], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.78
    return m


def mat_foliage(folder, two_sided_color=True):
    m = bpy.data.materials.new("foliage")
    m.use_nodes = True
    m.blend_method = 'CLIP'
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = load_image(folder, "LeafAtlas")
    uv = nt.nodes.new("ShaderNodeUVMap")
    nt.links.new(uv.outputs["UV"], img.inputs["Vector"])
    mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'
    mul.inputs[0].default_value = 1.0
    nt.links.new(col.outputs["Color"], mul.inputs[6])
    nt.links.new(img.outputs["Color"], mul.inputs[7])
    nt.links.new(mul.outputs[2], bsdf.inputs["Base Color"])
    # cắt theo alpha của ảnh lá
    gt = nt.nodes.new("ShaderNodeMath"); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = 0.45
    nt.links.new(img.outputs["Alpha"], gt.inputs[0])
    nt.links.new(gt.outputs[0], bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 0.6
    up_normal(nt, bsdf, 0.55)
    if "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = 0.15
    if "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = 0.0
    return m


def mat_grass():
    m = bpy.data.materials.new("grass")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    nt.links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.7
    up_normal(nt, bsdf, 0.8)
    if "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = 0.1
    return m


def mat_water():
    m = bpy.data.materials.new("water")
    m.use_nodes = True
    m.blend_method = 'BLEND'
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(col.outputs["Color"], sep.inputs["Color"])
    # nông -> sâu: xanh ngọc trong -> xanh đậm đục
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (0.16, 0.42, 0.42, 1)
    ramp.color_ramp.elements[1].color = (0.01, 0.07, 0.1, 1)
    nt.links.new(sep.outputs["Red"], ramp.inputs["Fac"])
    foam = nt.nodes.new("ShaderNodeMix"); foam.data_type = 'RGBA'
    foam.inputs[7].default_value = (0.92, 0.96, 0.96, 1)
    nt.links.new(sep.outputs["Green"], foam.inputs[0])
    nt.links.new(ramp.outputs["Color"], foam.inputs[6])
    nt.links.new(foam.outputs[2], bsdf.inputs["Base Color"])
    pw = nt.nodes.new("ShaderNodeMath"); pw.operation = 'POWER'; pw.inputs[1].default_value = 0.7
    nt.links.new(sep.outputs["Red"], pw.inputs[0])
    a = nt.nodes.new("ShaderNodeMath"); a.operation = 'MULTIPLY_ADD'
    a.inputs[1].default_value = 0.62; a.inputs[2].default_value = 0.34
    nt.links.new(pw.outputs[0], a.inputs[0])
    a2 = nt.nodes.new("ShaderNodeMath"); a2.operation = 'MAXIMUM'
    nt.links.new(a.outputs[0], a2.inputs[0]); nt.links.new(sep.outputs["Green"], a2.inputs[1])
    nt.links.new(a2.outputs[0], bsdf.inputs["Alpha"])
    bsdf.inputs["Roughness"].default_value = 0.04
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.8
    # sóng nhỏ
    noise = nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value = 3.5
    bump = nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.08
    nt.links.new(noise.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return m


def mat_glow():
    m = bpy.data.materials.new("glow")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    nt.links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(col.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 0.6
    bsdf.inputs["Roughness"].default_value = 0.2
    return m


def mat_pet():
    m = bpy.data.materials.new("pet")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    col = vcol(nt)
    nt.links.new(col.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.65
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = 0.3
    return m


def import_ply(folder, name, mat, smooth=True):
    path = os.path.join(folder, name + ".ply")
    if not os.path.exists(path):
        return None
    bpy.ops.wm.ply_import(filepath=path)
    o = bpy.context.active_object
    o.name = name
    me = o.data
    me.transform(CONV)
    me.flip_normals()
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    me.materials.append(mat)
    return o


def setup_world(scn, fog, sun_info):
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    nt = world.node_tree
    bg = nt.nodes["Background"]
    sky = nt.nodes.new("ShaderNodeTexSky")
    sky.sky_type = 'NISHITA'
    sky.sun_elevation = math.radians(sun_info["pitch"])
    sky.sun_rotation = math.radians(180 - sun_info["yaw"])
    sky.sun_intensity = 0.4
    sky.air_density = 1.2
    sky.dust_density = 1.5
    nt.links.new(sky.outputs["Color"], bg.inputs["Color"])
    bg.inputs["Strength"].default_value = 0.18
    scn.world = world


def flat_background(scn, color):
    """Nền 1 màu như camera Unity SolidColor (bãi săn cũ): trời Nishita vẫn chiếu sáng, chỉ thay phần camera nhìn thấy."""
    nt = scn.world.node_tree
    bg = nt.nodes["Background"]
    out = nt.nodes["World Output"]
    flat = nt.nodes.new("ShaderNodeBackground")
    flat.inputs["Color"].default_value = (color[0], color[1], color[2], 1)
    flat.inputs["Strength"].default_value = 1.0
    lp = nt.nodes.new("ShaderNodeLightPath")
    mix = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(lp.outputs["Is Camera Ray"], mix.inputs[0])
    nt.links.new(bg.outputs[0], mix.inputs[1])
    nt.links.new(flat.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs["Surface"])


def tint_object(o, tint, cache):
    """Như PropModels.Tint(..., whole): pha màu gốc của model về `tint` theo mức tint[3]."""
    for i, slot in enumerate(o.material_slots):
        m = slot.material
        if m is None or not m.use_nodes:
            continue
        key = (m.name, tuple(tint))
        if key not in cache:
            c = m.copy()
            nt = c.node_tree
            bsdf = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
            if bsdf is not None:
                mix = nt.nodes.new("ShaderNodeMixRGB")
                mix.blend_type = 'MULTIPLY'
                mix.inputs[0].default_value = tint[3]
                mix.inputs[2].default_value = (tint[0] * 1.6, tint[1] * 1.6, tint[2] * 1.6, 1)
                inp = bsdf.inputs["Base Color"]
                if inp.is_linked:
                    nt.links.new(inp.links[0].from_socket, mix.inputs[1])
                else:
                    mix.inputs[1].default_value = inp.default_value
                nt.links.new(mix.outputs[0], inp)
            cache[key] = c
        o.material_slots[i].material = cache[key]


def setup_sun(scn, sun_info):
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    sun.data.energy = 2.4
    sun.data.angle = math.radians(3)
    sun.data.color = (1.0, 0.96, 0.88)
    # hướng nắng Unity: Euler(pitch, yaw, 0) * (0, 0, 1)
    p, y = math.radians(sun_info["pitch"]), math.radians(sun_info["yaw"])
    fwd = (math.cos(p) * math.sin(y), -math.sin(p), math.cos(p) * math.cos(y))
    d = u2b(fwd)
    sun.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scn.collection.objects.link(sun)


def setup_compositor(scn, fog):
    scn.use_nodes = True
    vl = scn.view_layers[0]
    vl.use_pass_mist = True
    scn.world.mist_settings.start = fog["start"]
    scn.world.mist_settings.depth = fog["end"] - fog["start"]
    scn.world.mist_settings.falloff = 'LINEAR'
    nt = scn.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    rl = nt.nodes.new("CompositorNodeRLayers")
    mix = nt.nodes.new("CompositorNodeMixRGB")
    mix.inputs[2].default_value = (fog["color"][0], fog["color"][1], fog["color"][2], 1)
    nt.links.new(rl.outputs["Mist"], mix.inputs[0])
    nt.links.new(rl.outputs["Image"], mix.inputs[1])
    hs = nt.nodes.new("CompositorNodeHueSat")
    hs.inputs["Saturation"].default_value = 1.05
    nt.links.new(mix.outputs[0], hs.inputs["Image"])
    comp = nt.nodes.new("CompositorNodeComposite")
    nt.links.new(hs.outputs[0], comp.inputs[0])


def add_pets(folder, pets, mat):
    path = os.path.join(folder, "pet.ply")
    if not os.path.exists(path):
        return
    base = import_ply(folder, "pet", mat)
    if base is None:
        return
    for i, p in enumerate(pets):
        o = base if i == 0 else base.copy()
        if i > 0:
            bpy.context.scene.collection.objects.link(o)
        o.location = u2b(p["pos"])
        o.rotation_euler = (0, 0, math.radians(-p["yaw"]))


def add_models(models):
    """Model ngoài (GardenPreview --models): nạp FBX 1 lần mỗi ô, đặt từng món ở chỗ / xoay / tỉ lệ của món như SceneryModels.Place."""
    src = {}
    for m in models:
        if m["slot"] in src:
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=m["file"])
        new = [o for o in bpy.data.objects if o not in before]
        root = bpy.data.objects.new(m["slot"] + "_src", None)
        bpy.context.scene.collection.objects.link(root)
        for o in new:
            if o.parent is None:
                o.parent = root
        src[m["slot"]] = root
    bounds = {}
    bpy.context.view_layer.update()
    for slot, root in src.items():   # khung bao (Blender: z lên) của file, cho món đặt theo chiều cao (ModelMount.Place)
        lo, hi = [1e9] * 3, [-1e9] * 3
        for o in root.children_recursive:
            if o.type != 'MESH':
                continue
            for corner in o.bound_box:
                w = o.matrix_world @ mathutils.Vector(corner)
                for k in range(3):
                    lo[k], hi[k] = min(lo[k], w[k]), max(hi[k], w[k])
        bounds[slot] = (lo, hi)
    tint_cache = {}
    for i, m in enumerate(models):
        root = src[m["slot"]]
        holder = bpy.data.objects.new("%s_%d" % (m["slot"], i), None)
        bpy.context.scene.collection.objects.link(holder)
        holder.location = u2b(m["pos"])
        holder.rotation_euler = (0, 0, math.radians(-m["yaw"]))
        holder.scale = (m["scale"],) * 3
        fit = None
        if m.get("height"):
            lo, hi = bounds[m["slot"]]
            h = max(1e-4, hi[2] - lo[2])
            k = m["height"] / h
            fit = bpy.data.objects.new("fit_%d" % i, None)
            bpy.context.scene.collection.objects.link(fit)
            fit.parent = holder
            fit.scale = (k, k, k)
            fit.location = (-(lo[0] + hi[0]) * 0.5 * k, -(lo[1] + hi[1]) * 0.5 * k, -lo[2] * k)
        for o in root.children_recursive:
            if o.type != 'MESH':
                continue
            c = o.copy()
            bpy.context.scene.collection.objects.link(c)
            c.parent = fit or holder
            c.matrix_parent_inverse = Matrix.Identity(4)
            c.matrix_basis = o.matrix_world.copy()   # gốc file ở gốc toạ độ → toạ độ thế giới của mảnh = toạ độ trong file
            for mod in list(c.modifiers):
                if mod.type == 'ARMATURE':
                    c.modifiers.remove(mod)
            if m.get("tint"):
                tint_object(c, m["tint"], tint_cache)
    for root in src.values():
        for o in list(root.children_recursive):
            bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.objects.remove(root, do_unlink=True)
    if models:
        print("[garden] model ngoài:", ", ".join(sorted(src)), "×", len(models))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    folder, which, out = argv[0], argv[1], argv[2]
    samples = int(argv[3]) if len(argv) > 3 else 48
    os.makedirs(out, exist_ok=True)
    info = json.load(open(os.path.join(folder, "scene.json"), encoding="utf-8"))
    clear()
    scn = bpy.context.scene
    scn.render.engine = 'CYCLES'
    scn.cycles.samples = samples
    scn.cycles.use_denoising = False
    scn.cycles.max_bounces = 4
    scn.cycles.transparent_max_bounces = 12
    # gần với game (URP: tone Neutral + bão hòa +8): Standard + tương phản vừa
    scn.view_settings.view_transform = 'Standard'
    try:
        scn.view_settings.look = 'Medium Contrast'
        scn.view_settings.exposure = -0.35
    except Exception:
        pass
    setup_world(scn, info["fog"], info["sun"])
    if info.get("background"):
        flat_background(scn, info["background"])
    setup_sun(scn, info["sun"])
    mats = {
        "terrain": mat_terrain(folder), "solid": mat_solid(folder), "foliage": mat_foliage(folder),
        "grass": mat_grass(), "water": mat_water(), "glow": mat_glow(),
    }
    for name, mat in mats.items():
        import_ply(folder, name, mat, smooth=(name != "solid" or True))
    lawn = import_ply(folder, "lawn", mats["foliage"])
    if lawn is not None:
        lawn.visible_shadow = False   # game tắt đổ bóng cho thảm cỏ
    add_pets(folder, info.get("pets", []), mat_pet())
    add_models(info.get("models", []))
    setup_compositor(scn, info["fog"])
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scn.collection.objects.link(cam)
    scn.camera = cam
    tgt = bpy.data.objects.new("tgt", None)
    scn.collection.objects.link(tgt)
    con = cam.constraints.new('TRACK_TO')
    con.target = tgt
    con.track_axis = 'TRACK_NEGATIVE_Z'
    con.up_axis = 'UP_Y'
    cam.data.clip_end = 600
    names = [c["name"] for c in info["cameras"]] if which == "all" else which.split(",")
    for c in info["cameras"]:
        if c["name"] not in names:
            continue
        scn.render.resolution_x = c["w"]
        scn.render.resolution_y = c["h"]
        cam.location = u2b(c["pos"])
        tgt.location = u2b(c["target"])
        cam.data.sensor_fit = 'VERTICAL'
        cam.data.angle_y = math.radians(c["fov"])
        scn.render.filepath = os.path.join(out, c["name"] + ".png")
        bpy.ops.render.render(write_still=True)
        print("[garden] ->", scn.render.filepath)


main()
